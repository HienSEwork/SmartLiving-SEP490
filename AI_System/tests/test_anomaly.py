import pytest
from fastapi.testclient import TestClient

from app.main import app
from app.ml.anomaly import detect

client = TestClient(app)


def post(utility_type: str, readings: list):
    return client.post("/api/v1/anomaly", json={"utility_type": utility_type, "readings": readings})


@pytest.mark.parametrize(
    ("utility_type", "readings", "level"),
    [
        ("ELECTRICITY", [150, 140, 150, 155], None),
        ("ELECTRICITY", [150, 140, 150, 220], "LOW"),
        ("ELECTRICITY", [150, 140, 150, 260], "MEDIUM"),
        ("ELECTRICITY", [150, 140, 150, 330], "HIGH"),
        ("WATER", [6, 6, 7, 18], "HIGH"),
        ("WATER", [6, 6, 7, 6], None),
        ("ELECTRICITY", [150, 140, 150, 60], None),
    ],
)
def test_severity_follows_the_increase_over_the_room_baseline(utility_type, readings, level) -> None:
    result = detect(utility_type, readings)

    assert result["severity"] == level
    assert result["is_anomaly"] is (level is not None)


def test_a_small_absolute_increase_is_not_an_anomaly_even_when_the_percentage_is_large() -> None:
    result = detect("WATER", [1, 1, 1, 2.5])

    assert result["deviation_percent"] == 150
    assert result["is_anomaly"] is False


def test_the_baseline_is_the_median_so_one_past_spike_does_not_hide_a_new_one() -> None:
    result = detect("ELECTRICITY", [150, 150, 600, 150, 320])

    assert result["baseline_median"] == 150
    assert result["severity"] == "HIGH"


def test_a_steady_room_flags_a_moderate_jump_through_the_robust_score() -> None:
    result = detect("ELECTRICITY", [100, 101, 99, 100, 102, 145])

    assert result["robust_z"] is not None and result["robust_z"] > 5
    assert result["severity"] == "LOW"


def test_the_route_returns_the_baseline_deviation_and_a_vietnamese_message() -> None:
    body = post("ELECTRICITY", [150, 140, 150, 330]).json()

    assert body["baseline_median"] == 150
    assert body["deviation_percent"] == 120
    assert body["severity"] == "HIGH"
    assert "Điện" in body["message"] and "kWh" in body["message"]


@pytest.mark.parametrize(
    "payload",
    [
        {"utility_type": "GAS", "readings": [1, 2, 3]},
        {"utility_type": "WATER", "readings": [1, 2]},
        {"utility_type": "WATER", "readings": [1, -2, 3]},
        {"utility_type": "WATER", "readings": list(range(30))},
    ],
)
def test_invalid_input_is_rejected(payload) -> None:
    assert client.post("/api/v1/anomaly", json=payload).status_code == 422
