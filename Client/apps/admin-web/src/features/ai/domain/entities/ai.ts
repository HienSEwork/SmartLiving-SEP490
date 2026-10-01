export interface AiDiagnosisItem {
  id: string;
  roomCode: string;
  residentName: string;
  equipmentType: string;
  faultLabel: string;
  confidence: number;
  guidance: string;
  spareParts: string[];
  severity: "CRITICAL" | "WARNING" | "NORMAL";
  createdAt: string;
}

export interface AiTriageScenario {
  id: string;
  name: string;
  equipment: string;
  symptom: string;
  faultLabel: string;
  confidence: number;
  rootCause: string;
  guidance: string;
  spareParts: string[];
  severity: "CRITICAL" | "WARNING" | "NORMAL";
}
