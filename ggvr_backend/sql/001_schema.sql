CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TYPE handedness AS ENUM (
    'RIGHT',
    'LEFT',
    'AMBIDEXTROUS',
    'UNKNOWN'
);

CREATE TYPE experience_level AS ENUM (
    'NONE',
    'LOW',
    'MEDIUM',
    'HIGH',
    'UNKNOWN'
);

CREATE TYPE session_status AS ENUM (
    'ACTIVE',
    'COMPLETED',
    'ABORTED'
);

CREATE TYPE gesture_type AS ENUM (
    'STATIC',
    'DYNAMIC'
);

CREATE TABLE IF NOT EXISTS participant (
    participant_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    participant_code TEXT NOT NULL UNIQUE,
    handedness handedness NOT NULL DEFAULT 'UNKNOWN',
    vr_experience_level experience_level NOT NULL DEFAULT 'UNKNOWN',
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS game_session (
    session_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    participant_id UUID NOT NULL
        REFERENCES participant(participant_id)
        ON DELETE CASCADE,

    started_at TIMESTAMPTZ NOT NULL,
    ended_at TIMESTAMPTZ NULL,

    session_status session_status NOT NULL DEFAULT 'ACTIVE',

    game_version TEXT NULL
);

CREATE INDEX IF NOT EXISTS idx_game_session_participant_started_at
    ON game_session(participant_id, started_at DESC);

CREATE TABLE IF NOT EXISTS gesture (
    gesture_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    gesture_label TEXT NOT NULL UNIQUE,
    gesture_type gesture_type NOT NULL,

    description TEXT NULL,

    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

INSERT INTO gesture (gesture_label, gesture_type, description)
VALUES
    ('debug_recording', 'DYNAMIC', 'Default debug capture'),
    ('unknown', 'DYNAMIC', 'Fallback gesture label')
ON CONFLICT (gesture_label) DO NOTHING;

CREATE TABLE IF NOT EXISTS joint_schema (
    schema_version TEXT PRIMARY KEY,

    skeleton_type TEXT NOT NULL,

    joint_count INTEGER NOT NULL,
    value_count INTEGER NOT NULL,

    joint_order JSONB NOT NULL,
    value_order JSONB NOT NULL,

    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),

    CHECK (joint_count > 0),
    CHECK (value_count > 0)
);

INSERT INTO joint_schema (
    schema_version,
    skeleton_type,
    joint_count,
    value_count,
    joint_order,
    value_order
)
VALUES (
    'openxr_hand_26_v1',
    'OpenXR Hand Skeleton',
    26,
    7,
    '[
        "Palm",
        "Wrist",
        "ThumbMetacarpal",
        "ThumbProximal",
        "ThumbDistal",
        "ThumbTip",
        "IndexMetacarpal",
        "IndexProximal",
        "IndexIntermediate",
        "IndexDistal",
        "IndexTip",
        "MiddleMetacarpal",
        "MiddleProximal",
        "MiddleIntermediate",
        "MiddleDistal",
        "MiddleTip",
        "RingMetacarpal",
        "RingProximal",
        "RingIntermediate",
        "RingDistal",
        "RingTip",
        "LittleMetacarpal",
        "LittleProximal",
        "LittleIntermediate",
        "LittleDistal",
        "LittleTip"
    ]'::jsonb,
    '["px", "py", "pz", "rx", "ry", "rz", "rw"]'::jsonb
)
ON CONFLICT (schema_version) DO NOTHING;

CREATE TABLE IF NOT EXISTS gesture_recording (
    recording_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),

    session_id UUID NOT NULL
        REFERENCES game_session(session_id)
        ON DELETE CASCADE,

    gesture_id UUID NOT NULL
        REFERENCES gesture(gesture_id)
        ON DELETE RESTRICT,

    recorded_at TIMESTAMPTZ NOT NULL,

    duration_ms INTEGER NOT NULL,
    frame_count INTEGER NOT NULL,

    frame_schema_version TEXT NOT NULL DEFAULT 'openxr_hand_26_v1'
        REFERENCES joint_schema(schema_version)
        ON DELETE RESTRICT,

    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),

    CHECK (duration_ms >= 0),
    CHECK (frame_count > 0)
);

CREATE INDEX IF NOT EXISTS idx_gesture_recording_session_recorded_at
    ON gesture_recording(session_id, recorded_at DESC);

CREATE INDEX IF NOT EXISTS idx_gesture_recording_gesture_recorded_at
    ON gesture_recording(gesture_id, recorded_at DESC);

CREATE INDEX IF NOT EXISTS idx_gesture_recording_recorded_at
    ON gesture_recording(recorded_at DESC);

CREATE TABLE IF NOT EXISTS recording_frame_state (
    recording_id UUID NOT NULL
        REFERENCES gesture_recording(recording_id)
        ON DELETE CASCADE,

    frame_index INTEGER NOT NULL,
    elapsed_time REAL NOT NULL,

    hmd_px REAL NULL,
    hmd_py REAL NULL,
    hmd_pz REAL NULL,

    hmd_rx REAL NULL,
    hmd_ry REAL NULL,
    hmd_rz REAL NULL,
    hmd_rw REAL NULL,

    left_hand_scale REAL NULL,
    right_hand_scale REAL NULL,

    left_joints REAL[][] NULL,
    right_joints REAL[][] NULL,

    PRIMARY KEY (recording_id, frame_index),

    CHECK (frame_index >= 0),
    CHECK (elapsed_time >= 0),

    CHECK (
        left_joints IS NULL OR
        (
            COALESCE(array_ndims(left_joints), 0) = 2
            AND COALESCE(array_length(left_joints, 1), 0) = 26
            AND COALESCE(array_length(left_joints, 2), 0) = 7
        )
    ),

    CHECK (
        right_joints IS NULL OR
        (
            COALESCE(array_ndims(right_joints), 0) = 2
            AND COALESCE(array_length(right_joints, 1), 0) = 26
            AND COALESCE(array_length(right_joints, 2), 0) = 7
        )
    )
);

CREATE TABLE IF NOT EXISTS participant_gesture_metrics (
    participant_metric_id  SERIAL  PRIMARY KEY,
    participant_id INTEGER NOT NULL REFERENCES participant(participant_id),
    gesture_id INTEGER NOT NULL REFERENCES gesture(gesture_id),
    UNIQUE (participant_id, gesture_id),
    speed_mean FLOAT, speed_max FLOAT, speed_std FLOAT,
    accel_mean FLOAT, accel_max FLOAT, accel_std FLOAT,
    jerk_mean FLOAT, jerk_max  FLOAT, jerk_std  FLOAT,
    curv_mean FLOAT, curv_max  FLOAT, curv_std  FLOAT
);

 
CREATE TABLE IF NOT EXISTS recording_metrics (
    recording_metrics_id SERIAL  PRIMARY KEY,
    recording_id INTEGER NOT NULL REFERENCES gesture_recording(recording_id) ON DELETE CASCADE,
    speed_mean  FLOAT, speed_max FLOAT, speed_std FLOAT,
    accel_mean  FLOAT, accel_max FLOAT, accel_std FLOAT,
    jerk_mean   FLOAT, jerk_max  FLOAT, jerk_std  FLOAT,
    curv_mean  FLOAT, curv_max  FLOAT, curv_std  FLOAT
);

CREATE TABLE IF NOT EXISTS gold_standard_frames (
    gold_standard_id SERIAL PRIMARY KEY ON DELETE CASCADE,
    gesture_id    INTEGER NOT NULL REFERENCES gesture(gesture_id),
    elapsed_time FLOAT   NOT NULL,
    
    hmd_px REAL NULL,
    hmd_py REAL NULL,
    hmd_pz REAL NULL,

    hmd_rx REAL NULL,
    hmd_ry REAL NULL,
    hmd_rz REAL NULL,
    hmd_rw REAL NULL,

    left_hand_scale REAL NULL,
    right_hand_scale REAL NULL,

    left_joints REAL[][] NULL,
    right_joints REAL[][] NULL,

    CHECK (frame_index >= 0),
    CHECK (elapsed_time >= 0),

    CHECK (
        left_joints IS NULL OR
        (
            COALESCE(array_ndims(left_joints), 0) = 2
            AND COALESCE(array_length(left_joints, 1), 0) = 26
            AND COALESCE(array_length(left_joints, 2), 0) = 7
        )
    ),

    CHECK (
        right_joints IS NULL OR
        (
            COALESCE(array_ndims(right_joints), 0) = 2
            AND COALESCE(array_length(right_joints, 1), 0) = 26
            AND COALESCE(array_length(right_joints, 2), 0) = 7
        )
    )
);

CREATE TABLE IF NOT EXISTS gold_standard_metric (
    gold_metrics_id SERIAL  PRIMARY KEY,
    gesture_id INTEGER NOT NULL UNIQUE REFERENCES gesture(gesture_id),
    speed_mean FLOAT, speed_max FLOAT, speed_std FLOAT,
    accel_mean FLOAT, accel_max FLOAT, accel_std FLOAT,
    jerk_mean FLOAT, jerk_max  FLOAT, jerk_std  FLOAT,
    curv_mean FLOAT, curv_max  FLOAT, curv_std  FLOAT
);