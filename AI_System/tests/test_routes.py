from fastapi.testclient import TestClient

from app.main import app

client = TestClient(app)


def test_health() -> None:
    response = client.get("/health")
    assert response.status_code == 200
    assert response.json()["status"] == "UP"


def test_anomaly_demo() -> None:
    response = client.post(
        "/api/v1/anomaly",
        json={"utility_type": "ELECTRICITY", "readings": [10, 11, 12, 22]},
    )
    assert response.status_code == 200
    assert response.json()["is_anomaly"] is True
