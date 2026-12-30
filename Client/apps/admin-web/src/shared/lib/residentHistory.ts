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
};
