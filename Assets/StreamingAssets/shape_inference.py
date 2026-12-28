import argparse
import json

from ultralytics import YOLO


RESULT_PREFIX = "__UNITY_RESULT__"


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--model", required=True)
    parser.add_argument("--image", required=True)
    parser.add_argument("--confidence", type=float, default=0.25)
    args = parser.parse_args()

    model = YOLO(args.model)
    result = model.predict(
        source=args.image,
        conf=args.confidence,
        verbose=False,
    )[0]

    detections = []
    if result.boxes is not None:
        for box in result.boxes:
            class_id = int(box.cls[0].item())
            confidence = float(box.conf[0].item())
            detections.append(
                {
                    "label": str(model.names[class_id]),
                    "confidence": confidence,
                }
            )

    print(RESULT_PREFIX + json.dumps({"detections": detections}, ensure_ascii=False))


if __name__ == "__main__":
    main()
