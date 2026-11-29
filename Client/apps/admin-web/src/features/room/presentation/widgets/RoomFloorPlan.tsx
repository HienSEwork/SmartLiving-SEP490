import { useRef, useState } from "react";
import { DoorOpen } from "lucide-react";
import { DetailList } from "../../../../shared/ui/WorkspaceUi";
import { roomStatusLabels, type Room } from "../../domain/room";
import { formatMoney } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

const tones = {
  Occupied: "border-blue-200 bg-blue-50", Vacant: "border-emerald-200 bg-emerald-50",
  Maintenance: "border-amber-200 bg-amber-50", Inactive: "border-slate-200 bg-slate-100",
};
const floorName = (floor: number | null) => floor === null ? t("Chưa ghi tầng") : floor === 0 ? t("Tầng trệt") : t("Tầng {0}", floor);

export function RoomFloorPlan({ rooms, houseName, busy, onDetail }: {
  rooms: Room[]; houseName: string; busy: boolean; onDetail: (roomId: string) => void;
}) {
  const [selectedId, select] = useState<string>();
  const detailRef = useRef<HTMLElement>(null);
  const selected = rooms.find(room => room.id === selectedId) ?? rooms[0];
  if (!selected) return null;
  const floors = new Map<number | null, Room[]>();
  for (const room of rooms) {
    const floor = floors.get(room.floor) ?? [];
    floor.push(room);
    floors.set(room.floor, floor);
  }
  return (
    <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.85fr)_minmax(255px,1fr)]">
      <section className="rounded-2xl border border-slate-200 bg-white p-4 sm:p-5" aria-label={t("Sơ đồ phòng theo tầng")}>
        <h2 className="mb-5 text-lg font-semibold tracking-tight">{t("Sơ đồ phòng ·")} {houseName}</h2>
        <div className="space-y-5">
          {[...floors].sort(([a], [b]) => (a ?? Infinity) - (b ?? Infinity)).map(([floor, items]) => (
            <div key={String(floor)} className="grid items-start gap-2 sm:grid-cols-[64px_minmax(0,1fr)]">
              <h3 className="pt-1 text-xs font-semibold text-slate-600">{floorName(floor)}</h3>
              <div className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,98px),1fr))] gap-2">
                {items.map(room => (
                  <button key={room.id} type="button" aria-pressed={selected.id === room.id} onClick={() => {
                    select(room.id);
                    if (window.matchMedia("(max-width: 767px)").matches) detailRef.current?.focus();
                  }}
                    className={`min-w-0 rounded-lg border px-3 py-3 text-left transition focus-visible:outline-blue-600 ${tones[room.status]} ${selected.id === room.id ? "ring-2 ring-inset ring-blue-600" : "hover:border-blue-400"}`}>
                    <strong className="block break-words text-sm">{room.roomCode}</strong>
                    <span className="mt-1 block text-xs text-slate-600">{roomStatusLabels[room.status]}</span>
                  </button>
                ))}
              </div>
            </div>
          ))}
        </div>
      </section>
      <section ref={detailRef} tabIndex={-1} aria-label={t("Thông tin phòng đang chọn")} className="rounded-2xl border border-slate-200 bg-white p-5 xl:sticky xl:top-20">
        <span className="inline-grid h-10 w-10 place-items-center rounded-xl bg-blue-50 text-blue-700"><DoorOpen size={20} aria-hidden="true" /></span>
        <h2 className="mt-4 text-xl font-semibold tracking-tight">{t("Phòng")} {selected.roomCode}</h2>
        <p className="mt-1 text-sm text-slate-500">{houseName} · {floorName(selected.floor)}</p>
        <DetailList rows={[[t("Trạng thái"), roomStatusLabels[selected.status]], [t("Giá thuê / tháng"), formatMoney(selected.monthlyPrice)],
          [t("Diện tích"), selected.area === null ? t("Chưa ghi") : `${selected.area} m²`], [t("Sức chứa"), t("{0} người", selected.capacity)]]} />
        <button type="button" disabled={busy} onClick={() => onDetail(selected.id)} className="rounded-lg border border-blue-200 px-4 py-2.5 text-sm font-semibold text-blue-700 hover:bg-blue-50">{t("Xem chi tiết phòng")}</button>
      </section>
    </div>
  );
}
