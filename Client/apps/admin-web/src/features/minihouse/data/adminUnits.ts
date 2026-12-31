// Administrative units after the 2025 merger: 34 provinces and cities, 3,321 wards and communes, no district level.
// vnAdminUnits.json is derived from github.com/thanglequoc/vietnamese-provinces-database, release v5.2.0, MIT licence
// (vnAdminUnits.LICENSE.txt). To update it, take the new release's province and ward names.

export interface Province {
  /** Short name, as stored with a Mini-House: "Cần Thơ". */
  name: string;
  /** "Thành phố Cần Thơ". */
  full: string;
  wards: string[];
}

/** Loaded only when a screen needs it, so the list stays out of the main bundle. */
export const loadProvinces = (): Promise<Province[]> => import("./vnAdminUnits.json").then((m) => m.default as Province[]);
