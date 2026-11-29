import { t } from "../../../shared/i18n/language";

export type RoomStatus = "Vacant" | "Occupied" | "Maintenance" | "Inactive";

export interface RoomOccupant {
  id: string;
  fullName: string;
  checkInDate: string;
  isRepresentative: boolean;
}

export interface Room {
  id: string;
  miniHouseId: string;
  roomCode: string;
  floor: number | null;
  area: number | null;
  monthlyPrice: number;
  capacity: number;
  status: RoomStatus;
  electricMeterCode: string | null;
  waterMeterCode: string | null;
  description: string | null;
  createdAt: string;
  updatedAt: string;
  occupants?: RoomOccupant[];
}

export interface RoomHouse { id: string; name: string }
export type RoomInput = Pick<Room, "roomCode" | "floor" | "area" | "monthlyPrice" | "capacity" |
  "electricMeterCode" | "waterMeterCode" | "description">;

export class RoomApiError extends Error {
  constructor(message: string, public readonly field?: string) { super(message); }
}

export const roomStatusLabels: Record<RoomStatus, string> = {
  Vacant: t("Trống"), Occupied: t("Đang ở"), Maintenance: t("Bảo trì"), Inactive: t("Ngừng sử dụng"),
};
