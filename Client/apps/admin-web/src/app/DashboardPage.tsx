import { useEffect, useState } from "react";
import { GATEWAY_API_URL } from "../shared/api/gateway";

type MiniHouse = {
  id: string;
  name: string;
  address: string;
  roomCount: number;
  occupiedRooms: number;
};

export function DashboardPage() {
  const [houses, setHouses] = useState<MiniHouse[]>([]);
  const [status, setStatus] = useState("Loading...");

  useEffect(() => {
    fetch(`${GATEWAY_API_URL}/minihouses`)
      .then((response) => {
        if (!response.ok) throw new Error("API request failed");
        return response.json();
      })
      .then((payload) => {
        setHouses(payload.data);
        setStatus("Connected through the API Gateway");
      })
      .catch(() => {
        setStatus("API Gateway is offline. Start SmartLiving.Gateway (:8088) and the Core API.");
        setHouses([]);
      });
  }, []);

  const rooms = houses.reduce((sum, house) => sum + house.roomCount, 0);
  const occupied = houses.reduce((sum, house) => sum + house.occupiedRooms, 0);
  const rate = rooms ? Math.round((occupied / rooms) * 100) : 0;

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-4 rounded-3xl bg-forest-100 p-10">
        <div>
          <p className="mb-2 text-xs font-extrabold tracking-[0.16em] text-forest-700">OWNER CONSOLE</p>
          <h2 className="max-w-xl text-4xl font-semibold tracking-tight text-slate-900">Make every room easier to operate.</h2>
          <p className="mt-3 max-w-lg text-slate-600">Manage Mini-Houses, residents, utilities, and maintenance from one place.</p>
        </div>
        <span className="rounded-full border border-slate-200 bg-white px-4 py-2 text-sm text-slate-500">● {status}</span>
      </div>
      <section className="grid grid-cols-2 gap-3 md:grid-cols-4">
        <Metric label="Properties" value={houses.length} />
        <Metric label="Total rooms" value={rooms} />
        <Metric label="Occupied rooms" value={occupied} />
        <Metric label="Occupancy rate" value={`${rate}%`} />
      </section>
      <section className="rounded-2xl border border-slate-200 bg-white p-6">
        <h3 className="mb-4 text-xl font-semibold">Mini-Houses</h3>
        <div className="grid gap-3 md:grid-cols-2">
          {houses.map((house) => (
            <article key={house.id} className="rounded-xl bg-slate-50 p-4">
              <h4 className="font-semibold">{house.name}</h4>
              <p className="text-sm text-slate-500">{house.address}</p>
              <p className="mt-3 text-xs text-slate-500">{house.occupiedRooms}/{house.roomCount} rooms occupied</p>
            </article>
          ))}
        </div>
      </section>
    </div>
  );
}

function Metric({ label, value }: { label: string; value: number | string }) {
  return (
    <article className="rounded-2xl border border-slate-200 bg-white p-5">
      <span className="text-sm text-slate-500">{label}</span>
      <strong className="mt-2 block text-3xl">{value}</strong>
    </article>
  );
}
