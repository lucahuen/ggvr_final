from __future__ import annotations

import csv
import json
import os
import uuid
from contextlib import asynccontextmanager
from datetime import datetime, timezone
from typing import Any

import asyncpg
from fastapi import FastAPI, File, HTTPException, UploadFile

DATABASE_URL = os.getenv(
    "DATABASE_URL",
    "postgresql://ggvr:ggvr_password@localhost:5432/ggvr",
)

DEFAULT_PARTICIPANT_CODE = os.getenv("GGVR_DEFAULT_PARTICIPANT_CODE", "default")
DEFAULT_SESSION_ID = uuid.UUID(
    os.getenv("GGVR_DEFAULT_SESSION_ID", "00000000-0000-4000-8000-000000000001")
)
DEFAULT_FRAME_SCHEMA_VERSION = os.getenv(
    "GGVR_FRAME_SCHEMA_VERSION",
    "openxr_hand_26_v1",
)

APP_VERSION = "0.5.0"
SESSION_STATUS_ACTIVE = "ACTIVE"
VALUE_ORDER = ["px", "py", "pz", "rx", "ry", "rz", "rw"]
HAND_LABELS = {"left": "Left", "right": "Right"}

FRAME_STATE_REQUIRED_COLUMNS = {
    "frame_index",
    "elapsed_time",
    "hmd_px",
    "hmd_py",
    "hmd_pz",
    "hmd_rx",
    "hmd_ry",
    "hmd_rz",
    "hmd_rw",
    "left_hand_scale",
    "right_hand_scale",
}

JOINTS_REQUIRED_COLUMNS = {
    "frame_index",
    "hand",
    "joint_name",
    "px",
    "py",
    "pz",
    "rx",
    "ry",
    "rz",
    "rw",
}

JOINT_VALUE_COLUMNS = (
    "px",
    "py",
    "pz",
    "rx",
    "ry",
    "rz",
    "rw",
)

FrameStateRow = dict[str, Any]
JointSamplesByFrame = dict[int, dict[str, dict[str, list[float]]]]
RecordingFrameInsertRow = tuple[Any, ...]


@asynccontextmanager
async def lifespan(app: FastAPI):
    app.state.pool = await asyncpg.create_pool(DATABASE_URL, min_size=1, max_size=5)
    try:
        yield
    finally:
        await app.state.pool.close()


app = FastAPI(title="GGVR Backend", version=APP_VERSION, lifespan=lifespan)


@app.get("/health")
async def health() -> dict[str, Any]:
    async with app.state.pool.acquire() as conn:
        database_ok = await conn.fetchval("SELECT 1") == 1

    return {"ok": True, "database": database_ok}


@app.post("/upload-recording")
async def upload_recording(
    joints: UploadFile = File(...),
    frame_state: UploadFile = File(...),
    metadata: UploadFile = File(...),
) -> dict[str, Any]:
    joints_bytes = await read_uploaded_file(joints, "joints")
    frame_state_bytes = await read_uploaded_file(frame_state, "frame_state")
    metadata_bytes = await read_uploaded_file(metadata, "metadata")

    metadata_obj = parse_metadata(metadata_bytes)
    recording_uuid = parse_uuid(
        metadata_obj.get("recording_id"), "metadata.recording_id"
    )
    recorded_at = parse_datetime(
        metadata_obj.get("recorded_at_utc"),
        "metadata.recorded_at_utc",
    )
    duration_ms = parse_duration_ms(metadata_obj.get("duration_seconds"))
    metadata_frame_count = parse_frame_count(metadata_obj.get("frame_count"))
    gesture_label_value = parse_gesture_label(metadata_obj.get("gesture_label"))
    frame_schema_version = parse_frame_schema_version(
        metadata_obj.get("frame_schema_version")
    )
    game_version = metadata_obj.get("game_version") or metadata_obj.get("app_version")

    frame_state_rows = parse_frame_state_csv(frame_state_bytes)
    joint_samples = parse_joints_csv(joints_bytes)

    if metadata_frame_count != len(frame_state_rows):
        raise bad_request(
            "metadata.frame_count does not match frame_state.csv rows. "
            f"metadata={metadata_frame_count}, frame_state={len(frame_state_rows)}"
        )

    async with app.state.pool.acquire() as conn:
        async with conn.transaction():
            joint_order = await fetch_joint_order(conn, frame_schema_version)
            frame_insert_rows = build_recording_frame_rows(
                frame_state_rows=frame_state_rows,
                joint_samples=joint_samples,
                joint_order=joint_order,
            )

            participant_id = await upsert_default_participant(conn)
            await upsert_default_game_session(
                conn=conn,
                participant_id=participant_id,
                started_at=recorded_at,
                game_version=game_version,
            )

            gesture_id = await fetch_gesture_id(conn, gesture_label_value)

            await upsert_gesture_recording(
                conn=conn,
                recording_id=recording_uuid,
                session_id=DEFAULT_SESSION_ID,
                gesture_id=gesture_id,
                recorded_at=recorded_at,
                duration_ms=duration_ms,
                frame_count=len(frame_state_rows),
                frame_schema_version=frame_schema_version,
            )

            await replace_recording_frame_states(
                conn=conn,
                recording_id=recording_uuid,
                rows=frame_insert_rows,
            )

    return {
        "ok": True,
        "recording_id": str(recording_uuid),
        "frame_count": len(frame_state_rows),
    }


def parse_uuid(value: str, field_name: str) -> uuid.UUID:
    try:
        return uuid.UUID(value)
    except ValueError as exc:
        raise bad_request(f"Invalid UUID in {field_name}: {value}") from exc


def parse_datetime(value: Any, field_name: str) -> datetime:
    if not value:
        raise bad_request(f"Missing required datetime: {field_name}")

    try:
        parsed = datetime.fromisoformat(str(value).replace("Z", "+00:00"))
    except ValueError as exc:
        raise bad_request(f"Invalid datetime in {field_name}: {value}") from exc

    if parsed.tzinfo is None:
        return parsed.replace(tzinfo=timezone.utc)

    return parsed.astimezone(timezone.utc)


def parse_duration_ms(value: Any) -> int:
    try:
        duration_seconds = float(value)
    except (TypeError, ValueError) as exc:
        raise bad_request("metadata.duration_seconds must be a number") from exc

    if duration_seconds < 0:
        raise bad_request("metadata.duration_seconds must be non-negative")

    return round(duration_seconds * 1000)


def parse_frame_count(value: Any) -> int:
    try:
        frame_count = int(value)
    except (TypeError, ValueError) as exc:
        raise bad_request("metadata.frame_count must be an integer") from exc

    if frame_count <= 0:
        raise bad_request("metadata.frame_count must be greater than 0")

    return frame_count


def parse_gesture_label(value: Any) -> str:
    label = str(value or "").strip()

    if not label:
        raise bad_request("metadata.gesture_label is required")

    if len(label) > 128:
        raise bad_request("metadata.gesture_label must be 128 characters or shorter")

    return label


def parse_frame_schema_version(value: Any) -> str:
    schema_version = str(value or "").strip()

    if not schema_version:
        raise bad_request("metadata.frame_schema_version is required")

    if len(schema_version) > 128:
        raise bad_request(
            "metadata.frame_schema_version must be 128 characters or shorter"
        )

    return schema_version


def parse_metadata(raw_bytes: bytes) -> dict[str, Any]:
    metadata = decode_json_object(raw_bytes, "metadata")

    required_fields = {
        "recording_id",
        "recorded_at_utc",
        "gesture_label",
        "duration_seconds",
        "frame_count",
        "frame_schema_version",
    }
    missing_fields = sorted(required_fields - set(metadata))

    if missing_fields:
        raise bad_request(f"metadata is missing required fields: {missing_fields}")

    return metadata


async def read_uploaded_file(upload: UploadFile, file_label: str) -> bytes:
    raw_bytes = await upload.read()

    if not raw_bytes:
        raise bad_request(f"{file_label} file is empty")

    return raw_bytes


def decode_json_object(raw_bytes: bytes, file_label: str) -> dict[str, Any]:
    try:
        value = json.loads(raw_bytes.decode("utf-8-sig"))
    except UnicodeDecodeError as exc:
        raise bad_request(f"{file_label} file must be UTF-8") from exc
    except json.JSONDecodeError as exc:
        raise bad_request(f"{file_label} file is not valid JSON: {exc}") from exc

    if not isinstance(value, dict):
        raise bad_request(f"{file_label} root must be a JSON object")

    return value


def decode_csv_rows(raw_bytes: bytes, file_label: str) -> list[dict[str, str]]:
    try:
        text = raw_bytes.decode("utf-8-sig")
    except UnicodeDecodeError as exc:
        raise bad_request(f"{file_label} must be UTF-8") from exc

    reader = csv.DictReader(text.splitlines())

    if not reader.fieldnames:
        raise bad_request(f"{file_label} must contain a header row")

    return list(reader)


def require_columns(
    rows: list[dict[str, str]],
    required_columns: set[str],
    file_label: str,
) -> None:
    if not rows:
        raise bad_request(f"{file_label} contains no rows")

    actual_columns = set(rows[0].keys())
    missing_columns = sorted(required_columns - actual_columns)

    if missing_columns:
        raise bad_request(
            f"{file_label} is missing required columns: {missing_columns}"
        )


def parse_required_int(
    raw_value: Any,
    column_name: str,
    file_label: str,
    row_number: int,
) -> int:
    if raw_value in (None, ""):
        raise bad_request(f"{file_label} row {row_number}: {column_name} is required")

    try:
        return int(str(raw_value))
    except ValueError as exc:
        raise bad_request(
            f"{file_label} row {row_number}: invalid integer in {column_name}: {raw_value}"
        ) from exc


def parse_required_float(
    raw_value: Any,
    column_name: str,
    file_label: str,
    row_number: int,
) -> float:
    if raw_value in (None, ""):
        raise bad_request(f"{file_label} row {row_number}: {column_name} is required")

    try:
        return float(str(raw_value))
    except ValueError as exc:
        raise bad_request(
            f"{file_label} row {row_number}: invalid float in {column_name}: {raw_value}"
        ) from exc


def parse_optional_float(
    row: dict[str, str],
    column_name: str,
    file_label: str,
    row_number: int,
) -> float | None:
    raw_value = row.get(column_name)

    if raw_value in (None, ""):
        return None

    return parse_required_float(raw_value, column_name, file_label, row_number)


def parse_frame_state_csv(frame_state_bytes: bytes) -> list[FrameStateRow]:
    file_label = "frame_state.csv"
    rows = decode_csv_rows(frame_state_bytes, file_label)
    require_columns(rows, FRAME_STATE_REQUIRED_COLUMNS, file_label)

    parsed_rows: list[FrameStateRow] = []
    seen_frame_indices: set[int] = set()

    for row_number, row in enumerate(rows, start=2):
        frame_index = parse_required_int(
            row.get("frame_index"),
            "frame_index",
            file_label,
            row_number,
        )

        if frame_index in seen_frame_indices:
            raise bad_request(
                f"{file_label} row {row_number}: duplicate frame_index {frame_index}"
            )

        seen_frame_indices.add(frame_index)
        parsed_rows.append(
            {
                "frame_index": frame_index,
                "elapsed_time": parse_required_float(
                    row.get("elapsed_time"),
                    "elapsed_time",
                    file_label,
                    row_number,
                ),
                "hmd_px": parse_optional_float(row, "hmd_px", file_label, row_number),
                "hmd_py": parse_optional_float(row, "hmd_py", file_label, row_number),
                "hmd_pz": parse_optional_float(row, "hmd_pz", file_label, row_number),
                "hmd_rx": parse_optional_float(row, "hmd_rx", file_label, row_number),
                "hmd_ry": parse_optional_float(row, "hmd_ry", file_label, row_number),
                "hmd_rz": parse_optional_float(row, "hmd_rz", file_label, row_number),
                "hmd_rw": parse_optional_float(row, "hmd_rw", file_label, row_number),
                "left_hand_scale": parse_optional_float(
                    row,
                    "left_hand_scale",
                    file_label,
                    row_number,
                ),
                "right_hand_scale": parse_optional_float(
                    row,
                    "right_hand_scale",
                    file_label,
                    row_number,
                ),
            }
        )

    parsed_rows.sort(key=lambda item: item["frame_index"])
    validate_contiguous_frame_indices(parsed_rows)

    return parsed_rows


def validate_contiguous_frame_indices(frame_state_rows: list[FrameStateRow]) -> None:
    for expected_frame_index, row in enumerate(frame_state_rows):
        actual_frame_index = row["frame_index"]

        if actual_frame_index != expected_frame_index:
            raise bad_request(
                "frame_state.csv frame_index values must be contiguous from 0. "
                f"Expected {expected_frame_index}, got {actual_frame_index}."
            )


def parse_joints_csv(joints_bytes: bytes) -> JointSamplesByFrame:
    file_label = "joints.csv"
    rows = decode_csv_rows(joints_bytes, file_label)
    require_columns(rows, JOINTS_REQUIRED_COLUMNS, file_label)

    samples_by_frame: JointSamplesByFrame = {}

    for row_number, row in enumerate(rows, start=2):
        frame_index = parse_required_int(
            row.get("frame_index"),
            "frame_index",
            file_label,
            row_number,
        )
        hand = parse_hand(row.get("hand"), file_label, row_number)
        joint_name = parse_joint_name(row.get("joint_name"), file_label, row_number)
        joint_values = [
            parse_required_float(row.get(column), column, file_label, row_number)
            for column in JOINT_VALUE_COLUMNS
        ]

        hand_samples = samples_by_frame.setdefault(frame_index, {}).setdefault(hand, {})

        if joint_name in hand_samples:
            raise bad_request(
                f"{file_label} row {row_number}: duplicate joint {joint_name} "
                f"for frame_index={frame_index}, hand={hand}"
            )

        hand_samples[joint_name] = joint_values

    return samples_by_frame


def parse_hand(raw_value: Any, file_label: str, row_number: int) -> str:
    hand = HAND_LABELS.get(str(raw_value or "").strip().lower())

    if hand is None:
        raise bad_request(
            f"{file_label} row {row_number}: invalid hand value: {raw_value}"
        )

    return hand


def parse_joint_name(raw_value: Any, file_label: str, row_number: int) -> str:
    joint_name = str(raw_value or "").strip()

    if not joint_name:
        raise bad_request(f"{file_label} row {row_number}: joint_name is required")

    return joint_name


def build_recording_frame_rows(
    frame_state_rows: list[FrameStateRow],
    joint_samples: JointSamplesByFrame,
    joint_order: list[str],
) -> list[RecordingFrameInsertRow]:
    frame_indices = {row["frame_index"] for row in frame_state_rows}
    extra_joint_frame_indices = sorted(set(joint_samples) - frame_indices)

    if extra_joint_frame_indices:
        raise bad_request(
            "joints.csv contains frame_index values missing from frame_state.csv: "
            f"{extra_joint_frame_indices[:10]}"
        )

    return [
        build_recording_frame_row(
            row, joint_samples.get(row["frame_index"], {}), joint_order
        )
        for row in frame_state_rows
    ]


def build_recording_frame_row(
    frame_state_row: FrameStateRow,
    frame_joint_samples: dict[str, dict[str, list[float]]],
    joint_order: list[str],
) -> RecordingFrameInsertRow:
    frame_index = frame_state_row["frame_index"]

    return (
        frame_index,
        frame_state_row["elapsed_time"],
        frame_state_row["hmd_px"],
        frame_state_row["hmd_py"],
        frame_state_row["hmd_pz"],
        frame_state_row["hmd_rx"],
        frame_state_row["hmd_ry"],
        frame_state_row["hmd_rz"],
        frame_state_row["hmd_rw"],
        frame_state_row["left_hand_scale"],
        frame_state_row["right_hand_scale"],
        build_hand_joint_array(
            frame_joint_samples.get("Left"), joint_order, "Left", frame_index
        ),
        build_hand_joint_array(
            frame_joint_samples.get("Right"), joint_order, "Right", frame_index
        ),
    )


def build_hand_joint_array(
    hand_samples: dict[str, list[float]] | None,
    joint_order: list[str],
    hand_label: str,
    frame_index: int,
) -> list[list[float]] | None:
    if not hand_samples:
        return None

    expected_joints = set(joint_order)
    actual_joints = set(hand_samples)
    missing_joints = sorted(expected_joints - actual_joints)
    extra_joints = sorted(actual_joints - expected_joints)

    if missing_joints or extra_joints:
        raise bad_request(
            f"joints.csv frame_index={frame_index}, hand={hand_label}: "
            "joint set does not match schema. "
            f"Missing={missing_joints}, extra={extra_joints}"
        )

    return [hand_samples[joint_name] for joint_name in joint_order]


def parse_jsonb_string_array(value: Any, field_name: str) -> list[str]:
    parsed = json.loads(value) if isinstance(value, str) else value

    if not isinstance(parsed, list) or not all(
        isinstance(item, str) for item in parsed
    ):
        raise server_error(f"joint_schema.{field_name} must be a JSON array of strings")

    return parsed


async def fetch_joint_order(conn: asyncpg.Connection, schema_version: str) -> list[str]:
    row = await conn.fetchrow(
        """
        SELECT joint_count, value_count, joint_order, value_order
        FROM joint_schema
        WHERE schema_version = $1;
        """,
        schema_version,
    )

    if row is None:
        raise server_error(f"Missing joint_schema row: {schema_version}")

    joint_order = parse_jsonb_string_array(row["joint_order"], "joint_order")
    value_order = parse_jsonb_string_array(row["value_order"], "value_order")

    if row["joint_count"] != len(joint_order):
        raise server_error("joint_schema.joint_count does not match joint_order length")

    if row["value_count"] != len(value_order):
        raise server_error("joint_schema.value_count does not match value_order length")

    if value_order != VALUE_ORDER:
        raise server_error(f"Unsupported joint_schema.value_order: {value_order}")

    return joint_order


async def upsert_default_participant(conn: asyncpg.Connection) -> uuid.UUID:
    return await conn.fetchval(
        """
        INSERT INTO participant (participant_code)
        VALUES ($1)
        ON CONFLICT (participant_code)
        DO UPDATE SET participant_code = EXCLUDED.participant_code
        RETURNING participant_id;
        """,
        DEFAULT_PARTICIPANT_CODE,
    )


async def upsert_default_game_session(
    conn: asyncpg.Connection,
    participant_id: uuid.UUID,
    started_at: datetime,
    game_version: Any,
) -> None:
    await conn.execute(
        """
        INSERT INTO game_session (
            session_id,
            participant_id,
            started_at,
            session_status,
            game_version
        )
        VALUES ($1, $2, $3, $4, $5)
        ON CONFLICT (session_id)
        DO UPDATE SET
            participant_id = EXCLUDED.participant_id,
            started_at = LEAST(game_session.started_at, EXCLUDED.started_at),
            session_status = EXCLUDED.session_status,
            game_version = COALESCE(EXCLUDED.game_version, game_session.game_version);
        """,
        DEFAULT_SESSION_ID,
        participant_id,
        started_at,
        SESSION_STATUS_ACTIVE,
        str(game_version) if game_version is not None else None,
    )


async def fetch_gesture_id(conn: asyncpg.Connection, gesture_label: str) -> uuid.UUID:
    gesture_id = await conn.fetchval(
        """
        SELECT gesture_id
        FROM gesture
        WHERE gesture_label = $1;
        """,
        gesture_label,
    )

    if gesture_id is None:
        raise bad_request(
            f"Unknown gesture_label: {gesture_label}. "
            "Insert it into the gesture table before uploading recordings."
        )

    return gesture_id


async def upsert_gesture_recording(
    conn: asyncpg.Connection,
    recording_id: uuid.UUID,
    session_id: uuid.UUID,
    gesture_id: uuid.UUID,
    recorded_at: datetime,
    duration_ms: int,
    frame_count: int,
    frame_schema_version: str,
) -> None:
    await conn.execute(
        """
        INSERT INTO gesture_recording (
            recording_id,
            session_id,
            gesture_id,
            recorded_at,
            duration_ms,
            frame_count,
            frame_schema_version
        )
        VALUES ($1, $2, $3, $4, $5, $6, $7)
        ON CONFLICT (recording_id)
        DO UPDATE SET
            session_id = EXCLUDED.session_id,
            gesture_id = EXCLUDED.gesture_id,
            recorded_at = EXCLUDED.recorded_at,
            duration_ms = EXCLUDED.duration_ms,
            frame_count = EXCLUDED.frame_count,
            frame_schema_version = EXCLUDED.frame_schema_version;
        """,
        recording_id,
        session_id,
        gesture_id,
        recorded_at,
        duration_ms,
        frame_count,
        frame_schema_version,
    )


async def replace_recording_frame_states(
    conn: asyncpg.Connection,
    recording_id: uuid.UUID,
    rows: list[RecordingFrameInsertRow],
) -> None:
    await conn.execute(
        "DELETE FROM recording_frame_state WHERE recording_id = $1;",
        recording_id,
    )

    await conn.executemany(
        """
        INSERT INTO recording_frame_state (
            recording_id,
            frame_index,
            elapsed_time,
            hmd_px,
            hmd_py,
            hmd_pz,
            hmd_rx,
            hmd_ry,
            hmd_rz,
            hmd_rw,
            left_hand_scale,
            right_hand_scale,
            left_joints,
            right_joints
        )
        VALUES (
            $1,
            $2,
            $3,
            $4,
            $5,
            $6,
            $7,
            $8,
            $9,
            $10,
            $11,
            $12,
            $13::real[][],
            $14::real[][]
        );
        """,
        [(recording_id, *row) for row in rows],
    )


def bad_request(detail: str) -> HTTPException:
    return HTTPException(status_code=400, detail=detail)


def server_error(detail: str) -> HTTPException:
    return HTTPException(status_code=500, detail=detail)
