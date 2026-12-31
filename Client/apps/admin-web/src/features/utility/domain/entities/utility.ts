import { t } from "../../../../shared/i18n/language";

export type ReadingKind = "Periodic" | "Starting" | "Closing";
export type UtilityKind = "Electricity" | "Water";
export const UTILITY_TEXT: Record<UtilityKind, { name: string; unit: string; meter: string }> = {
  Electricity: { name: t("điện"), unit: "kWh", meter: t("công tơ điện") },
  Water: { name: t("nước"), unit: "m³", meter: t("đồng hồ nước") },
};
export interface MeterReadingItem {
  id: string; roomId: string; utilityType: UtilityKind; periodMonth: string;
  readingKind: ReadingKind; previousIndex: number; currentIndex: number; consumption: number;
  isBilled: boolean; recordedAt: string; photoUrl?: string | null; note?: string | null;
}
export interface ElectricityInput {
  roomId: string; periodMonth: string; previousIndex: number; currentIndex: number;
  note?: string; photoUrl?: string;
  /** The meter was replaced in this period: previousIndex is the first index of the new meter and note is required. */
  meterReplaced?: boolean;
}
export interface TransferInput {
  destinationOccupancyId: string; sourcePreviousIndex: number; sourceClosingIndex: number;
  destinationStartingIndex: number; note?: string;
}
export interface ReadingRoom { id: string; miniHouseId: string; roomCode: string; status: string }
export interface ReadingHouse { id: string; name: string }
export interface TransferStay {
  id: string; roomId: string; roomCode: string; residentName: string;
  transferredFromId: string | null; checkInDate: string; status: string;
}
export function validateElectricity(input: ElectricityInput): string | null {
  if (!input.roomId || !/^\d{4}-(0[1-9]|1[0-2])$/.test(input.periodMonth)) return t("Chọn phòng và kỳ hợp lệ.");
  if (![input.previousIndex, input.currentIndex].every(v => Number.isFinite(v) && v >= 0 && v <= 9999999999.99 && Math.abs(v * 100 - Math.round(v * 100)) < 0.001)
    || input.currentIndex < input.previousIndex) return t("Chỉ số không âm, tối đa 2 chữ số thập phân; số mới không nhỏ hơn số cũ.");
  return null;
}
