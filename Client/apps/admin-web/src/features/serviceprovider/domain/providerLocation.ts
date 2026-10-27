export interface ProviderLocationValue {
  address: string;
  latitude: string;
  longitude: string;
}

export interface ProviderMapPoint { latitude: number; longitude: number }
export interface ProviderAddressChoice extends ProviderMapPoint { id: string; label: string }

export function providerPoint(value: ProviderLocationValue): ProviderMapPoint | null {
  if (!value.latitude.trim() || !value.longitude.trim()) return null;
  const latitude = Number(value.latitude), longitude = Number(value.longitude);
  return Number.isFinite(latitude) && Number.isFinite(longitude) && Math.abs(latitude) <= 90 && Math.abs(longitude) <= 180
    ? { latitude, longitude } : null;
}

export function placeProviderPin(value: ProviderLocationValue, point: ProviderMapPoint): ProviderLocationValue {
  if (!Number.isFinite(point.latitude) || !Number.isFinite(point.longitude) || Math.abs(point.latitude) > 90 || Math.abs(point.longitude) > 180) return value;
  const next = { ...value, latitude: point.latitude.toFixed(6), longitude: point.longitude.toFixed(6) };
  return providerPoint(next) ? next : value;
}

export function changeProviderAddress(value: ProviderLocationValue, address: string): ProviderLocationValue {
  return address === value.address ? value : { address, latitude: "", longitude: "" };
}
