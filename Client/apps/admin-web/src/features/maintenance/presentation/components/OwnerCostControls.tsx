import { useState } from "react";
import type { RequestDetail } from "../../domain/entities/maintenance";
import { AssessmentModal, CostShareModal, ReasonModal } from "./modals";
import type { PendingCost } from "./RequestDetailDrawer";
import { Button, formatMoney, useMaintenanceApi } from "./ui";
import { t } from "../../../../shared/i18n/language";

/**
 * BR-38 owner answers to a cost that waits for the resident (shown under the callout of the request detail): change the
 * split / re-assess once after a refusal, or go ahead / close without the resident's agreement after a refusal or 3 days.
 */
export function OwnerCostControls({ cost, detail, onDone }: {
  cost: PendingCost;
  detail: RequestDetail;
  onDone: (message: string) => void;
}) {
  const api = useMaintenanceApi();
  const [dialog, setDialog] = useState<"revise" | "alone" | null>(null);
  const quoteStage = cost.stage === "Quote";

  return (
    <>
      {cost.canRevise && (
        <Button size="sm" onClick={() => setDialog("revise")}>
          {quoteStage ? t("Điều chỉnh phần cư dân chịu") : t("Đánh giá lại")}
        </Button>
      )}
      {(cost.state === "ResidentDisagreed" || cost.overdue) && (
        <Button size="sm" variant="secondary" onClick={() => setDialog("alone")}>
          {quoteStage ? t("Cho sửa tiếp không cần cư dân đồng ý") : t("Đóng hồ sơ (không tự thu)")}
        </Button>
      )}
      {cost.state === "WaitingResident" && !cost.overdue && <span className="text-[11px] italic text-slate-500">{t("Đang chờ cư dân trả lời.")}</span>}

      {dialog === "revise" && cost.quote && (
        <CostShareModal
          quote={cost.quote}
          requestNo={detail.requestNo}
          mode="revise"
          onClose={() => setDialog(null)}
          onSubmit={async (share, note) => {
            await api.resolveQuoteShare(cost.quote!.id, "Revise", share, note);
            setDialog(null);
            onDone(t("Đã gửi cư dân đồng ý phần chi phí của {0}. Kỹ thuật viên chờ đến khi cư dân đồng ý.", detail.requestNo));
          }}
        />
      )}
      {dialog === "revise" && !cost.quote && (
        <AssessmentModal
          detail={detail}
          onClose={() => setDialog(null)}
          onSubmit={async (input) => {
            const result = await api.assess(detail.id, input);
            setDialog(null);
            onDone(result.status === "Closed"
              ? t("Đã đánh giá chi phí và đóng hồ sơ {0}.", detail.requestNo)
              : t("Đã gửi chi phí {0} cho cư dân xác nhận.", detail.requestNo));
          }}
        />
      )}
      {dialog === "alone" && (
        <ReasonModal
          title={quoteStage ? t("Cho sửa tiếp không cần cư dân đồng ý") : t("Đóng hồ sơ khi cư dân chưa đồng ý")}
          subtitle={quoteStage
            ? t("{0}: kỹ thuật viên được bắt đầu sửa. Phần cư dân chịu sẽ cần cư dân xác nhận sau khi sửa.", detail.requestNo)
            : t("{0}: khoản {1} sẽ không tự cộng vào khoản thu; bạn tự trao đổi với cư dân rồi ghi “Đã thu” hoặc miễn.", detail.requestNo, formatMoney(cost.residentShare))}
          label={t("Ghi chú (không bắt buộc, lưu vào dòng thời gian)")}
          confirmText={quoteStage ? t("Cho sửa tiếp") : t("Đóng hồ sơ")}
          onClose={() => setDialog(null)}
          onSubmit={async (note) => {
            if (cost.quote) await api.resolveQuoteShare(cost.quote.id, "Proceed", undefined, note);
            else await api.closeUnagreed(detail.id, note);
            setDialog(null);
            onDone(quoteStage ? t("Kỹ thuật viên {0} được bắt đầu sửa.", detail.requestNo) : t("Đã đóng hồ sơ {0}.", detail.requestNo));
          }}
        />
      )}
    </>
  );
}
