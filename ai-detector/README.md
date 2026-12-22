# ai-detector

Object detector used by Red's phone to reveal hidden devices (JSON contract v1.2, section 9).

- Model: Ultralytics YOLO11s (COCO, 80 classes), exported to ONNX. License: AGPL-3.0 (Ultralytics).
- File: `models/yolo11s.onnx` (Git LFS), opset 15.
- Input: `images`, float32, shape `[1, 3, 640, 640]` (RGB, values 0..1, NCHW, letterbox resize).
- Output: `output0`, shape `[1, 84, 8400]`: for each of 8400 candidates, 4 box values (cx, cy, w, h in 640x640 pixels) then 80 class scores. No objectness score; apply non-maximum suppression.
- Labels used by the game (exact strings): `clock` (COCO class 74), `potted plant` (58), `book` (73).
- Reveal rule (server): label equals the device's `hidden_in` and confidence >= 0.6.

## Test results (yolo11s, web photos, conf 0.25)

| Object | Best score |
|---|---|
| clock | 0.95 |
| book | 0.80 |
| potted plant | 0.84 (0.48 on one cluttered photo) |

The 0.6 threshold filters the false `book` detections seen (0.31 to 0.36). To confirm with real room photos.

## Reproduce

    python -m venv .venv && . .venv/bin/activate
    pip install -r requirements.txt
    yolo export model=yolo11s.pt format=onnx opset=15 imgsz=640
