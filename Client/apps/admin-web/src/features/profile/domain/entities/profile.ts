export interface UserProfile {
  id: string;
  email: string;
  displayName: string;
  phone: string;
  role: string;
  status: string;
  avatarUrl?: string;
  identityNo: string;
  identityIssuedDate: string;
  identityIssuedPlace: string;
  address: string;
  bio?: string;
}
