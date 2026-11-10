from __future__ import annotations

import io
import logging
import os
from functools import lru_cache
from pathlib import Path

log = logging.getLogger(__name__)

MODEL_DIR = Path(os.getenv("AI_VISION_MODEL", Path(__file__).resolve().parents[2] / "models" / "clip"))
MODEL_ID = "openai/clip-vit-base-patch32"

EQUIPMENT_PROMPTS: dict[str, list[str]] = {
    "AC": ["a wall-mounted air conditioner indoor unit", "an air conditioner remote control"],
    "HEATER": ["an electric water heater tank on a bathroom wall"],
    "FRIDGE": ["a refrigerator", "the inside of a refrigerator"],
    "WASHER": ["a washing machine"],
    "LIGHT": ["a ceiling light bulb", "a fluorescent tube lamp"],
    "OUTLET": ["an electrical wall outlet", "a light switch on a wall", "a circuit breaker panel"],
    "PLUMBING": ["a water faucet", "a bathroom sink", "a water pipe", "a shower head"],
    "TOILET": ["a toilet bowl", "a floor drain in a bathroom"],
    "NETWORK": ["a wifi router with antennas", "an internet modem"],
    "DOOR": ["a door lock", "a door handle", "a door hinge"],
}

FAULT_PROMPTS: dict[str, list[str]] = {
    "POSSIBLE_OVERHEATING": ["a burnt electrical outlet with black scorch marks", "smoke coming out of an appliance", "melted plastic from heat"],
    "ELECTRICAL_FAULT": ["a broken electrical outlet with exposed wires", "damaged electrical wiring"],
    "POSSIBLE_WATER_LEAK": ["water leaking from a pipe", "a dripping faucet", "a water puddle on the floor under a sink"],
    "AC_WATER_DRIP": ["water dripping from an indoor air conditioner unit", "a water stain on the wall below an air conditioner"],
    "CLOGGED_DRAIN": ["a clogged sink full of dirty standing water", "a blocked floor drain with standing water"],
    "LIGHT_FAULT": ["a broken light bulb", "a blackened burnt-out light bulb"],
    "DOOR_LOCK_FAULT": ["a broken door lock", "a damaged door hinge"],
    "NORMAL": ["an appliance in normal good condition", "a clean room with nothing broken"],
}


class ClipVision:
    def __init__(self, path: Path) -> None:
        import torch
        from transformers import CLIPModel, CLIPProcessor

        self.torch = torch
        self.model = CLIPModel.from_pretrained(path, local_files_only=True).eval()
        self.processor = CLIPProcessor.from_pretrained(path, local_files_only=True)

    def rank(self, image, groups: dict[str, list[str]]) -> dict[str, float]:
        names = [name for name, prompts in groups.items() for _ in prompts]
        prompts = [p for ps in groups.values() for p in ps]
        inputs = self.processor(text=prompts, images=image, return_tensors="pt", padding=True)
        with self.torch.no_grad():
            probs = self.model(**inputs).logits_per_image.softmax(dim=1)[0].tolist()
        scores: dict[str, float] = {}
        for name, p in zip(names, probs):
            scores[name] = scores.get(name, 0.0) + p
        return scores


@lru_cache(maxsize=1)
def model() -> ClipVision | None:
    if not (MODEL_DIR / "config.json").exists():
        return None
    try:
        return ClipVision(MODEL_DIR)
    except Exception:
        log.exception("Vision model could not be loaded from %s", MODEL_DIR)
        return None


class UnreadableImage(ValueError):
    pass


def open_image(data: bytes):
    from PIL import Image, UnidentifiedImageError

    try:
        image = Image.open(io.BytesIO(data))
        image.load()
    except (UnidentifiedImageError, OSError) as error:
        raise UnreadableImage("Ảnh không đọc được hoặc không phải ảnh JPG, PNG, WebP.") from error
    if min(image.size) < 32:
        raise UnreadableImage("Ảnh quá nhỏ để nhận dạng, hãy chụp lại rõ hơn.")
    return image.convert("RGB")


def analyze(data: bytes | None) -> dict | None:
    vision = model()
    if vision is None or not data:
        return None
    image = open_image(data)
    equipment = vision.rank(image, EQUIPMENT_PROMPTS)
    faults = vision.rank(image, FAULT_PROMPTS)
    top_equipment = max(equipment, key=equipment.get)
    top_fault = max(faults, key=faults.get)
    return {
        "equipment": top_equipment,
        "equipment_score": round(equipment[top_equipment], 4),
        "fault": None if top_fault == "NORMAL" else top_fault,
        "fault_score": round(faults[top_fault], 4),
    }


def download(target: Path = MODEL_DIR) -> Path:
    from transformers import CLIPModel, CLIPProcessor

    target.mkdir(parents=True, exist_ok=True)
    CLIPModel.from_pretrained(MODEL_ID).save_pretrained(target)
    CLIPProcessor.from_pretrained(MODEL_ID).save_pretrained(target)
    return target


if __name__ == "__main__":
    print(f"Saved {MODEL_ID} to {download()}")
