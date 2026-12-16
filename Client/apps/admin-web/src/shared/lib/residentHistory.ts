import { t } from "../i18n/language";

/** Entries of a resident's history (Core API `ResidentHistory`), shown on the resident file and in the audit log. */
export const RESIDENT_EVENT_LABEL: Record<string, string> = {
  RESIDENT_ADDED: t("Thêm vào danh sách cư dân"),
  RESIDENT_RETURNED: t("Quay lại thuê"),
  RESIDENT_REMOVED: t("Ngưng hồ sơ trước khi vào ở"),
  RESIDENT_ACCOUNT_ISSUED: t("Cấp tài khoản đăng nhập"),
  RESIDENT_ACCOUNT_REISSUED: t("Cấp lại mật khẩu tạm"),
  RESIDENT_LINK_REQUESTED: t("Gửi yêu cầu liên kết tài khoản"),
  RESIDENT_LINK_ACCEPTED: t("Cư dân đồng ý liên kết tài khoản"),
  RESIDENT_LINK_DECLINED: t("Cư dân từ chối liên kết tài khoản"),
  RESIDENT_LINK_REMOVED: t("Gỡ liên kết tài khoản"),
  RESIDENT_ASSIGNED: t("Xếp vào phòng"),
  RESIDENT_ASSIGNMENT_CHANGED: t("Đổi phòng trước khi vào ở"),
  RESIDENT_ASSIGNMENT_CANCELLED: t("Huỷ xếp phòng"),
  RESIDENT_CHECKED_IN: t("Nhận phòng"),
  RESIDENT_CHECKED_OUT: t("Trả phòng"),
  RESIDENT_TRANSFERRED: t("Chuyển phòng"),
  RESIDENT_REPRESENTATIVE_GIVEN: t("Trở thành người đại diện phòng"),
  RESIDENT_REPRESENTATIVE_ENDED: t("Thôi làm người đại diện phòng"),
  RESIDENT_TEMP_RESIDENCE_UPDATED: t("Cập nhật thông tin tạm trú"),
  RESIDENT_CONTRACT_HANDED_OVER: t("Chuyển hợp đồng cho người khác"),
  RESIDENT_CONTRACT_TAKEN_OVER: t("Nhận đứng tên hợp đồng"),
};
