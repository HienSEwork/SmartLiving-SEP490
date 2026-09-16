import { useEffect, useState } from "react";

type MiniHouse = {
  id: string;
  name: string;
  address: string;
  roomCount: number;
  occupiedRooms: number;
};

const apiUrl = import.meta.env.VITE_API_URL ?? "http://localhost:8080/api/v1";

export function App() {
  const [houses, setHouses] = useState<MiniHouse[]>([]);
  const [status, setStatus] = useState("Loading demo data...");

  useEffect(() => {
    fetch(`${apiUrl}/minihouses`)
      .then((response) => {
        if (!response.ok) throw new Error("API request failed");
        return response.json();
      })
      .then((payload) => {
        setHouses(payload.data);
        setStatus("Connected to SmartLiving Core API");
      })
      .catch(() => {
        setStatus("API is offline. Start Server on port 8080 to load live data.");
        setHouses([
          { id: "demo", name: "Demo Riverside", address: "Can Tho", roomCount: 12, occupiedRooms: 9 },
        ]);
      });
  }, []);

  return (
    <main className="shell">
      <header className="topbar">
        <div>
          <p className="eyebrow">SMARTLIVING OPERATIONS</p>
          <h1>Property overview</h1>
        </div>
        <span className="status">● {status}</span>
      </header>

      <section className="hero">
        <div>
          <p className="eyebrow">OWNER CONSOLE</p>
          <h2>Make every room easier to operate.</h2>
          <p className="muted">Manage Mini-Houses, residents, utilities, and maintenance from one place.</p>
        </div>
        <button onClick={() => window.location.reload()}>Refresh data</button>
      </section>

      <section className="metrics">
        <article><span>Properties</span><strong>{houses.length}</strong></article>
        <article><span>Total rooms</span><strong>{houses.reduce((sum, house) => sum + house.roomCount, 0)}</strong></article>
        <article><span>Occupied rooms</span><strong>{houses.reduce((sum, house) => sum + house.occupiedRooms, 0)}</strong></article>
        <article><span>Occupancy rate</span><strong>{occupancyRate(houses)}%</strong></article>
      </section>

      <section className="panel">
        <div className="panel-heading"><div><p className="eyebrow">PORTFOLIO</p><h3>Mini-Houses</h3></div><span>{houses.length} locations</span></div>
        <div className="house-grid">
          {houses.map((house) => <article className="house-card" key={house.id}>
            <div className="house-icon">⌂</div>
            <div><h4>{house.name}</h4><p className="muted">{house.address}</p></div>
            <div className="occupancy"><span>{house.occupiedRooms}/{house.roomCount} rooms occupied</span><div><i style={{ width: `${(house.occupiedRooms / house.roomCount) * 100}%` }} /></div></div>
          </article>)}
        </div>
      </section>
    </main>
  );
}

function occupancyRate(houses: MiniHouse[]) {
  const rooms = houses.reduce((sum, house) => sum + house.roomCount, 0);
  const occupied = houses.reduce((sum, house) => sum + house.occupiedRooms, 0);
  return rooms ? Math.round((occupied / rooms) * 100) : 0;
}
