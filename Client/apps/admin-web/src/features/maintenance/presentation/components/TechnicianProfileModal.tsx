import { useState } from "react";
import { describeError } from "../../domain/entities/maintenance";
import { Button, ErrorBanner, Field, Modal, inputClass } from "./ui";
import { t } from "../../../../shared/i18n/language";
import { nameProblem, phoneProblem } from "../../../../shared/lib/personInfo";

const SPECIALTIES = ["Electrical", "Plumbing", "AirConditioner", "Appliance", "Furniture", "Internet", "General"];

export interface ProfileValues {
  fullName: string;
  phone: string;
  specialty: string;
}

/**
 * The technician's own profile (UC-67). With `askName` false only the phone and specialty are asked: that is the
 * case when an account without them accepts its first invitation, and the name stays the account's own.
 */
export function TechnicianProfileModal({ title, subtitle, initial, askName = true, submitLabel, onClose, onSubmit }: {
  title: string;
  subtitle?: string;
  initial: ProfileValues;
  askName?: boolean;
  submitLabel: string;
  onClose: () => void;
  onSubmit: (values: ProfileValues) => Promise<void>;
}) {
  const [fullName, setFullName] = useState(initial.fullName);
  const [phone, setPhone] = useState(initial.phone);
  const [specialty, setSpecialty] = useState(initial.specialty);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const submit = async () => {
    const values = { fullName: fullName.trim(), phone: phone.trim(), specialty: specialty.trim() };
    if (askName && !values.fullName) return setError(t("Vui lòng nhập {0}.", t("họ tên")));
    const badName = askName ? nameProblem(values.fullName, t("Họ tên")) : null;
    if (badName) return setError(badName);
    if (!values.phone) return setError(t("Vui lòng nhập {0}.", t("số điện thoại")));
    const badPhone = phoneProblem(values.phone);
    if (badPhone) return setError(badPhone);
    if (!values.specialty) return setError(t("Vui lòng nhập {0}.", t("chuyên môn")));
    setBusy(true);
    setError(null);
    try {
      await onSubmit(values);
    } catch (e) {
      setError(describeError(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal title={title} subtitle={subtitle} onClose={onClose} footer={<>
      <Button variant="secondary" onClick={onClose}>{t("Huỷ")}</Button>
      <Button disabled={busy} onClick={() => void submit()}>{busy ? t("Đang lưu...") : submitLabel}</Button>
    </>}>
      <ErrorBanner message={error} onClose={() => setError(null)} />
      {askName && (
        <Field label={t("Họ tên")} required>
          <input className={inputClass} maxLength={150} value={fullName} onChange={(e) => setFullName(e.target.value)} />
        </Field>
      )}
      <Field label={t("Số điện thoại")} required hint={t("8–15 chữ số, có thể bắt đầu bằng +.")}>
        <input type="tel" className={inputClass} maxLength={20} value={phone} onChange={(e) => setPhone(e.target.value)} />
      </Field>
      <Field label={t("Chuyên môn")} required>
        <input className={inputClass} list="my-specialties" maxLength={80} value={specialty} onChange={(e) => setSpecialty(e.target.value)} />
        <datalist id="my-specialties">{SPECIALTIES.map((s) => <option key={s} value={s} />)}</datalist>
      </Field>
    </Modal>
  );
}
