import os
import webbrowser
from pathlib import Path

import psycopg2
import plotly.graph_objects as go

# =========================================================
# CONFIG
# =========================================================

DB_HOST = os.getenv("PGHOST", "localhost")
DB_PORT = int(os.getenv("PGPORT", "5432"))
DB_NAME = os.getenv("PGDATABASE", "ggvr")
DB_USER = os.getenv("PGUSER", "ggvr")
DB_PASSWORD = os.getenv("PGPASSWORD", "ggvr_password")

RECORDING_ID = os.getenv("GGVR_RECORDING_ID", "4a72e9aa-218e-4eb5-8bc5-b0ac05f1248d")

OUTPUT_HTML = "hand_visualization.html"
AUTO_OPEN_BROWSER = True

VIEW_MODE = "hmd_local"

JOINT_NAMES = [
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
    "LittleTip",
]

BONES = [
    (1, 0),
    (0, 2),
    (2, 3),
    (3, 4),
    (4, 5),
    (0, 6),
    (6, 7),
    (7, 8),
    (8, 9),
    (9, 10),
    (0, 11),
    (11, 12),
    (12, 13),
    (13, 14),
    (14, 15),
    (0, 16),
    (16, 17),
    (17, 18),
    (18, 19),
    (19, 20),
    (0, 21),
    (21, 22),
    (22, 23),
    (23, 24),
    (24, 25),
]


# =========================================================
# DB
# =========================================================


def get_connection():
    return psycopg2.connect(
        host=DB_HOST,
        port=DB_PORT,
        dbname=DB_NAME,
        user=DB_USER,
        password=DB_PASSWORD,
    )


def get_latest_recording_id(conn):
    with conn.cursor() as cur:
        cur.execute("""
            SELECT recording_id
            FROM gesture_recording
            ORDER BY recorded_at DESC
            LIMIT 1;
            """)
        row = cur.fetchone()

    if row is None:
        raise RuntimeError("gesture_recording is empty")

    return str(row[0])


def fetch_recording_frames(conn, recording_id):
    with conn.cursor() as cur:
        cur.execute(
            """
            SELECT
                gr.recording_id,
                g.gesture_label,

                rfs.frame_index,
                rfs.elapsed_time,

                rfs.hmd_px,
                rfs.hmd_py,
                rfs.hmd_pz,

                rfs.hmd_rx,
                rfs.hmd_ry,
                rfs.hmd_rz,
                rfs.hmd_rw,

                rfs.left_joints,
                rfs.right_joints
            FROM gesture_recording gr
            JOIN gesture g
                ON g.gesture_id = gr.gesture_id
            JOIN recording_frame_state rfs
                ON rfs.recording_id = gr.recording_id
            WHERE gr.recording_id = %s
            ORDER BY rfs.frame_index ASC;
            """,
            (recording_id,),
        )

        rows = cur.fetchall()

    if not rows:
        raise RuntimeError(f"No frames found for recording_id={recording_id}")

    frames = []

    for row in rows:
        frames.append(
            {
                "recording_id": str(row[0]),
                "gesture_label": row[1],
                "frame_index": int(row[2]),
                "elapsed_time": float(row[3]),
                "hmd_pos": [
                    to_float_or_none(row[4]),
                    to_float_or_none(row[5]),
                    to_float_or_none(row[6]),
                ],
                "hmd_rot": [
                    to_float_or_none(row[7]),
                    to_float_or_none(row[8]),
                    to_float_or_none(row[9]),
                    to_float_or_none(row[10]),
                ],
                "left_joints": normalize_joint_matrix(row[11]),
                "right_joints": normalize_joint_matrix(row[12]),
            }
        )

    return frames


def to_float_or_none(value):
    if value is None:
        return None

    return float(value)


def normalize_joint_matrix(matrix):
    if matrix is None:
        return None

    return [[float(value) for value in joint_row] for joint_row in matrix]


# =========================================================
# MATH
# =========================================================


def normalize_quaternion(q):
    x, y, z, w = q
    length = (x * x + y * y + z * z + w * w) ** 0.5

    if length == 0:
        return [0.0, 0.0, 0.0, 1.0]

    return [x / length, y / length, z / length, w / length]


def cross(a, b):
    return [
        a[1] * b[2] - a[2] * b[1],
        a[2] * b[0] - a[0] * b[2],
        a[0] * b[1] - a[1] * b[0],
    ]


def rotate_vector_by_quaternion(v, q):
    qx, qy, qz, qw = q
    q_vec = [qx, qy, qz]

    uv = cross(q_vec, v)
    uuv = cross(q_vec, uv)

    uv = [2.0 * qw * value for value in uv]
    uuv = [2.0 * value for value in uuv]

    return [
        v[0] + uv[0] + uuv[0],
        v[1] + uv[1] + uuv[1],
        v[2] + uv[2] + uuv[2],
    ]


def world_to_hmd_local(point_world, hmd_pos, hmd_rot):
    translated = [
        point_world[0] - hmd_pos[0],
        point_world[1] - hmd_pos[1],
        point_world[2] - hmd_pos[2],
    ]

    q = normalize_quaternion(hmd_rot)

    # inverse rotation для normalized quaternion = conjugate
    q_inverse = [-q[0], -q[1], -q[2], q[3]]

    return rotate_vector_by_quaternion(translated, q_inverse)


def joint_matrix_to_positions(joint_matrix):
    if joint_matrix is None:
        return None

    return [[joint[0], joint[1], joint[2]] for joint in joint_matrix]


def to_display_position(real_position, view_mode):
    if view_mode == "hmd_local":
        # real HMD-local:
        #   x = right
        #   y = up
        #   z = forward
        #
        # Plotly display:
        #   x = right
        #   y = forward
        #   z = up
        return [
            real_position[0],
            real_position[2],
            real_position[1],
        ]

    return [
        real_position[0],
        real_position[1],
        real_position[2],
    ]


def to_display_positions(real_positions, view_mode):
    if real_positions is None:
        return None

    return [to_display_position(position, view_mode) for position in real_positions]


# =========================================================
# FRAME PREPARATION
# =========================================================


def transform_frame(frame, view_mode):
    left_world = joint_matrix_to_positions(frame["left_joints"])
    right_world = joint_matrix_to_positions(frame["right_joints"])

    hmd_pos = frame["hmd_pos"]
    hmd_rot = frame["hmd_rot"]

    if view_mode == "world":
        left_real = left_world
        right_real = right_world
        hmd_real = hmd_pos if None not in hmd_pos else None

    elif view_mode == "hmd_local":
        if None in hmd_pos or None in hmd_rot:
            raise RuntimeError(
                "HMD position and rotation are required for hmd_local view"
            )

        left_real = None
        right_real = None

        if left_world is not None:
            left_real = [
                world_to_hmd_local(point, hmd_pos, hmd_rot) for point in left_world
            ]

        if right_world is not None:
            right_real = [
                world_to_hmd_local(point, hmd_pos, hmd_rot) for point in right_world
            ]

        hmd_real = [0.0, 0.0, 0.0]

    else:
        raise RuntimeError(f"Unsupported VIEW_MODE: {view_mode}")

    left_display = to_display_positions(left_real, view_mode)
    right_display = to_display_positions(right_real, view_mode)
    hmd_display = (
        to_display_position(hmd_real, view_mode) if hmd_real is not None else None
    )

    return {
        "recording_id": frame["recording_id"],
        "gesture_label": frame["gesture_label"],
        "frame_index": frame["frame_index"],
        "elapsed_time": frame["elapsed_time"],
        "left_real": left_real,
        "right_real": right_real,
        "hmd_real": hmd_real,
        "left_display": left_display,
        "right_display": right_display,
        "hmd_display": hmd_display,
    }


def compute_global_ranges(transformed_frames):
    xs = []
    ys = []
    zs = []

    for frame in transformed_frames:
        for key in ("left_display", "right_display"):
            points = frame[key]

            if points is None:
                continue

            for point in points:
                xs.append(point[0])
                ys.append(point[1])
                zs.append(point[2])

        hmd = frame["hmd_display"]

        if hmd is not None:
            xs.append(hmd[0])
            ys.append(hmd[1])
            zs.append(hmd[2])

    if not xs:
        return [-1, 1], [-1, 1], [-1, 1]

    x_min, x_max = min(xs), max(xs)
    y_min, y_max = min(ys), max(ys)
    z_min, z_max = min(zs), max(zs)

    center_x = (x_min + x_max) / 2.0
    center_y = (y_min + y_max) / 2.0
    center_z = (z_min + z_max) / 2.0

    max_extent = max(
        x_max - x_min,
        y_max - y_min,
        z_max - z_min,
        0.18,
    )

    half = max_extent / 2.0
    half *= 1.05

    return (
        [center_x - half, center_x + half],
        [center_y - half, center_y + half],
        [center_z - half, center_z + half],
    )


# =========================================================
# PLOTLY TRACES
# =========================================================


def make_joint_trace(display_points, real_points, color, name, showlegend):
    if display_points is None:
        return go.Scatter3d(
            x=[],
            y=[],
            z=[],
            mode="markers",
            marker=dict(size=4, color=color),
            name=name,
            showlegend=showlegend,
        )

    xs = [point[0] for point in display_points]
    ys = [point[1] for point in display_points]
    zs = [point[2] for point in display_points]

    hover_text = []

    for index, display_point in enumerate(display_points):
        real_point = real_points[index] if real_points is not None else display_point

        hover_text.append(
            f"{name}<br>"
            f"joint_index={index}<br>"
            f"joint_name={JOINT_NAMES[index]}<br>"
            f"<br>"
            f"display_x={display_point[0]:.6f}<br>"
            f"display_y={display_point[1]:.6f}<br>"
            f"display_z={display_point[2]:.6f}<br>"
            f"<br>"
            f"real_x={real_point[0]:.6f}<br>"
            f"real_y={real_point[1]:.6f}<br>"
            f"real_z={real_point[2]:.6f}"
        )

    return go.Scatter3d(
        x=xs,
        y=ys,
        z=zs,
        mode="markers",
        marker=dict(size=4, color=color),
        text=hover_text,
        hoverinfo="text",
        name=name,
        showlegend=showlegend,
    )


def make_bone_trace(display_points, color, name, showlegend):
    if display_points is None:
        return go.Scatter3d(
            x=[],
            y=[],
            z=[],
            mode="lines",
            line=dict(color=color, width=6),
            name=name,
            showlegend=showlegend,
            hoverinfo="skip",
        )

    xs = []
    ys = []
    zs = []

    for start_index, end_index in BONES:
        start = display_points[start_index]
        end = display_points[end_index]

        xs.extend([start[0], end[0], None])
        ys.extend([start[1], end[1], None])
        zs.extend([start[2], end[2], None])

    return go.Scatter3d(
        x=xs,
        y=ys,
        z=zs,
        mode="lines",
        line=dict(color=color, width=6),
        name=name,
        showlegend=showlegend,
        hoverinfo="skip",
    )


def make_hmd_trace(display_point, real_point, showlegend):
    if display_point is None:
        return go.Scatter3d(
            x=[],
            y=[],
            z=[],
            mode="markers",
            marker=dict(size=7, color="black", symbol="diamond"),
            name="HMD",
            showlegend=showlegend,
        )

    hover = (
        "HMD<br>"
        f"display_x={display_point[0]:.6f}<br>"
        f"display_y={display_point[1]:.6f}<br>"
        f"display_z={display_point[2]:.6f}<br>"
        f"<br>"
        f"real_x={real_point[0]:.6f}<br>"
        f"real_y={real_point[1]:.6f}<br>"
        f"real_z={real_point[2]:.6f}"
    )

    return go.Scatter3d(
        x=[display_point[0]],
        y=[display_point[1]],
        z=[display_point[2]],
        mode="markers",
        marker=dict(size=7, color="black", symbol="diamond"),
        text=[hover],
        hoverinfo="text",
        name="HMD",
        showlegend=showlegend,
    )


def make_traces(frame, showlegend):
    return [
        make_joint_trace(
            frame["left_display"],
            frame["left_real"],
            "red",
            "Left joints",
            showlegend,
        ),
        make_bone_trace(
            frame["left_display"],
            "red",
            "Left bones",
            showlegend,
        ),
        make_joint_trace(
            frame["right_display"],
            frame["right_real"],
            "blue",
            "Right joints",
            showlegend,
        ),
        make_bone_trace(
            frame["right_display"],
            "blue",
            "Right bones",
            showlegend,
        ),
        make_hmd_trace(
            frame["hmd_display"],
            frame["hmd_real"],
            showlegend,
        ),
    ]


# =========================================================
# FIGURE
# =========================================================


def make_title(frame):
    return (
        f"Recording {frame['recording_id']} | "
        f"gesture={frame['gesture_label']} | "
        f"frame={frame['frame_index']} | "
        f"t={frame['elapsed_time']:.3f}s | "
        f"view={VIEW_MODE}"
    )


def build_figure(transformed_frames):
    first = transformed_frames[0]
    x_range, y_range, z_range = compute_global_ranges(transformed_frames)

    frames = []

    for frame in transformed_frames:
        frames.append(
            go.Frame(
                name=str(frame["frame_index"]),
                data=make_traces(frame, showlegend=True),
                traces=[0, 1, 2, 3, 4],
                layout=go.Layout(
                    title=dict(
                        text=make_title(frame),
                        x=0.01,
                        y=0.98,
                        xanchor="left",
                        yanchor="top",
                    )
                ),
            )
        )

    slider_steps = []

    for frame in transformed_frames:
        frame_index = frame["frame_index"]

        slider_steps.append(
            dict(
                method="animate",
                args=[
                    [str(frame_index)],
                    dict(
                        mode="immediate",
                        frame=dict(duration=0, redraw=True),
                        transition=dict(duration=0),
                    ),
                ],
                label=str(frame_index),
            )
        )

    fig = go.Figure(
        data=make_traces(first, showlegend=True),
        frames=frames,
    )

    fig.update_layout(
        title=dict(
            text=make_title(first),
            x=0.01,
            y=0.98,
            xanchor="left",
            yanchor="top",
        ),
        scene=dict(
            domain=dict(x=[0.0, 1.0], y=[0.03, 0.91]),
            xaxis=dict(visible=False, range=x_range, autorange=False),
            yaxis=dict(visible=False, range=y_range, autorange=False),
            zaxis=dict(visible=False, range=z_range, autorange=False),
            bgcolor="white",
            aspectmode="cube",
            camera=dict(
                up=dict(x=0, y=0, z=1),
                eye=dict(x=0.0, y=-0.85, z=0.12),
                center=dict(x=0, y=0, z=0),
            ),
        ),
        showlegend=True,
        legend=dict(
            x=0.02,
            y=0.88,
            xanchor="left",
            yanchor="top",
            bgcolor="rgba(255,255,255,0.75)",
        ),
        margin=dict(l=10, r=10, t=55, b=120),
        updatemenus=[
            dict(
                type="buttons",
                direction="right",
                showactive=False,
                x=0.02,
                y=-0.05,
                xanchor="left",
                yanchor="top",
                pad=dict(r=10, t=0),
                buttons=[
                    dict(
                        label="Play",
                        method="animate",
                        args=[
                            None,
                            dict(
                                frame=dict(duration=45, redraw=True),
                                transition=dict(duration=0),
                                fromcurrent=True,
                                mode="immediate",
                            ),
                        ],
                    ),
                    dict(
                        label="Pause",
                        method="animate",
                        args=[
                            [None],
                            dict(
                                frame=dict(duration=0, redraw=False),
                                transition=dict(duration=0),
                                mode="immediate",
                            ),
                        ],
                    ),
                ],
            )
        ],
        sliders=[
            dict(
                active=0,
                x=0.02,
                y=-0.125,
                len=0.96,
                xanchor="left",
                yanchor="top",
                pad=dict(t=20, b=10),
                currentvalue=dict(
                    prefix="Frame: ",
                    visible=True,
                    xanchor="left",
                    font=dict(size=15),
                ),
                steps=slider_steps,
            )
        ],
    )

    return fig


# =========================================================
# SAVE / OPEN
# =========================================================


def save_and_open(fig):
    output_path = Path(OUTPUT_HTML).resolve()

    fig.write_html(
        str(output_path),
        include_plotlyjs="cdn",
        full_html=True,
        auto_open=False,
    )

    if AUTO_OPEN_BROWSER:
        webbrowser.open_new_tab(output_path.as_uri())


# =========================================================
# MAIN
# =========================================================


def main():
    with get_connection() as conn:
        recording_id = RECORDING_ID or get_latest_recording_id(conn)
        raw_frames = fetch_recording_frames(conn, recording_id)

    transformed_frames = [transform_frame(frame, VIEW_MODE) for frame in raw_frames]

    fig = build_figure(transformed_frames)
    save_and_open(fig)


if __name__ == "__main__":
    main()
