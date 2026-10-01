export type ResidentStatus = "ACTIVE" | "INACTIVE" | "PENDING_VERIFICATION";
export type TemporaryResidenceStatus = "COMPLETED" | "PENDING" | "EXPIRED";

export interface ResidentItem {
  id: string;
  userId?: string;
  fullName: string;
  identityNo: string; // CCCD / Passport
  phone: string;
  email: string;
  dateOfBirth?: string;
  gender: "MALE" | "FEMALE" | "OTHER";
  hometown: string;
  miniHouseId: string;
  miniHouseName: string;
  roomId: string;
  roomCode: string;
  isRepresentative: boolean;
  startDate: string;
  endDate?: string;
  emergencyContact: {
    name: string;
    relationship: string;
    phone: string;
  };
  tempResidenceStatus: TemporaryResidenceStatus;
  status: ResidentStatus;
  avatarUrl?: string;
}

export interface ResidentFilterState {
  searchQuery: string;
  miniHouseId: string;
  status: "ALL" | ResidentStatus;
  tempResidenceStatus: "ALL" | TemporaryResidenceStatus;
}
