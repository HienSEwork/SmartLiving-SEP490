export type UtilityType = "ELECTRICITY" | "WATER";

export interface MeterReadingItem {
  id: string;
  roomId: string;
  roomCode: string;
  residentName: string;
  periodMonth: string; // e.g. "2026-10"
  previousElectricity: number;
  currentElectricity: number;
  consumptionElectricity: number;
  electricityCost: number; // calculated at 3,500 VND/kWh
  previousWater: number;
  currentWater: number;
  consumptionWater: number;
  waterCost: number; // calculated at 15,000 VND/m³
  isBilled: boolean;
  anomalyDetected: boolean;
  anomalyReason?: string;
  recordedAt: string;
}

export interface BatchReadingPayload {
  roomId: string;
  currentElectricity: number;
  currentWater: number;
}
