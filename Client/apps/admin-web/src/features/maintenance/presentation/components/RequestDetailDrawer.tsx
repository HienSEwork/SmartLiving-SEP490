import { useEffect, useState, type ReactNode } from "react";
import {
  ASSIGNMENT_LABEL,
  COST_PARTY_LABEL,
  categoryLabel,
  describeError,
  type Assignment,
  type RequestDetail,
} from "../../domain/entities/maintenance";
import {
  AiDiagnosisCard,
  AttachmentList,
  Drawer,
  ErrorBanner,
  InfoGrid,
  Loading,
  PriorityBadge,
  ProgressBadge,
  SectionTitle,
  StatusBadge,
  Timeline,
  formatDateTime,
  formatMoney,
} from "./ui";

/** UC-47 / UC-61: everything about one request — report, photos, AI diagnosis, assignments, timeline, assessment. */
export function RequestDetailDrawer({ load, reloadKey = 0, onClose, actions }: {
  load: () => Promise<RequestDetail>;
  reloadKey?: number;
  onClose: () => void;
  actions?: (detail: RequestDetail) => ReactNode;
}) {
  const [detail, setDetail] = useState<RequestDetail | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setError(null);
    load()
      .then((data) => !cancelled && setDetail(data))
      .catch((e) => !cancelled && setError(describeError(e)));
    return () => {
      cancelled = true;
    };
  }, [reloadKey]); // `load` changes on every render; reload only when the caller bumps reloadKey

  return (
    <Drawer
      onClose={onClose}
      title={
        detail ? (
          <span className="flex flex-wrap items-center gap-2">
            <span className="font-mono">{detail.requestNo}</span>
            <StatusBadge status={detail.status} />
          </span>
        ) : (
          "Chi tiết yêu cầu"
        )
      }
      subtitle={detail && `${detail.location.miniHouseName} • Phòng ${detail.location.roomCode} • tạo lúc ${formatDateTime(detail.createdAt)}`}
      actions={detail && actions ? actions(detail) : undefined}
    >
      <ErrorBanner message={error} />
      {!detail && !error && <Loading />}
      {detail && <DetailBody detail={detail} />}
    </Drawer>
  );
}

function DetailBody({ detail }: { detail: RequestDetail }) {
  const report = detail.attachments.filter((a) => a.stage === "Report");
  const current = detail.currentAssignment;
  return (
    <>
      <section>
        <h3 className="text-base font-bold text-[#102A43]">{detail.title}</h3>
        <p className="mt-1 whitespace-pre-line text-sm text-[#60758A]">{detail.description}</p>
      </section>

      <InfoGrid
        items={[
          { label: "Hạng mục", value: categoryLabel(detail.category) },
          { label: "Mức ưu tiên", value: <PriorityBadge priority={detail.priority} /> },
          { label: "Cư dân báo", value: detail.resident.fullName },
          { label: "Thời gian mong muốn", value: formatDateTime(detail.preferredTime) },
          { label: "Cập nhật lần cuối", value: formatDateTime(detail.updatedAt) },
          { label: "Ngày hoàn thành / đóng hồ sơ", value: `${formatDateTime(detail.completedAt)} / ${formatDateTime(detail.closedAt)}` },
          ...(detail.cancelReason ? [{ label: "Lý do huỷ", value: detail.cancelReason }] : []),
        ]}
      />

      <section>
        <SectionTitle>Ảnh báo hỏng</SectionTitle>
        <AttachmentList attachments={report} requestId={detail.id} />
      </section>

      <section>
        <SectionTitle>Chẩn đoán AI (tham khảo)</SectionTitle>
        <AiDiagnosisCard diagnosis={detail.aiDiagnosis} />
      </section>

      <section>
        <SectionTitle>Phân công hiện tại</SectionTitle>
        {current ? <AssignmentCard assignment={current} /> : <p className="text-xs italic text-[#8C9BA8]">Chưa có kỹ thuật viên phụ trách.</p>}
      </section>

      {detail.assignments.length > 0 && (
        <section>
          <SectionTitle>Lịch sử phân công ({detail.assignments.length})</SectionTitle>
          <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white">
            <table className="w-full text-left text-xs">
              <thead className="bg-[#F8FAF9] text-[10px] font-bold uppercase tracking-wider text-[#60758A]">
                <tr>
                  <th className="px-3 py-2">Kỹ thuật viên</th>
                  <th className="px-3 py-2">Giao lúc</th>
                  <th className="px-3 py-2">Phân công</th>
                  <th className="px-3 py-2">Công việc</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {detail.assignments.map((a) => (
                  <tr key={a.id}>
                    <td className="px-3 py-2 font-semibold text-[#102A43]">{a.technicianName}</td>
                    <td className="px-3 py-2 text-[#60758A]">{formatDateTime(a.assignedAt)}</td>
                    <td className="px-3 py-2">{ASSIGNMENT_LABEL[a.status]}</td>
                    <td className="px-3 py-2">{a.taskProgress ? <ProgressBadge progress={a.taskProgress} /> : "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      {detail.assessment && (
        <section>
          <SectionTitle>Đánh giá chi phí</SectionTitle>
          <InfoGrid
            items={[
              { label: "Bên chịu chi phí", value: COST_PARTY_LABEL[detail.assessment.costParty] },
              ...(detail.assessment.materialCost != null && detail.assessment.laborCost != null
                ? [
                    { label: "Tiền vật tư (đã duyệt)", value: formatMoney(detail.assessment.materialCost) },
                    { label: "Tiền công thợ", value: formatMoney(detail.assessment.laborCost) },
                  ]
                : []),
              { label: "Tổng chi phí", value: formatMoney(detail.assessment.totalCost) },
              { label: "Cư dân chịu", value: formatMoney(detail.assessment.residentShare) },
              { label: "Đánh giá lúc", value: formatDateTime(detail.assessment.assessedAt) },
              ...(detail.assessment.note ? [{ label: "Ghi chú", value: detail.assessment.note }] : []),
            ]}
          />
        </section>
      )}

      <section>
        <SectionTitle>Dòng thời gian xử lý</SectionTitle>
        <Timeline events={detail.timeline} requestId={detail.id} />
      </section>
    </>
  );
}

export function AssignmentCard({ assignment }: { assignment: Assignment }) {
  const finished = assignment.taskProgress === "Completed" || assignment.taskProgress === "Failed";
  return (
    <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 text-xs">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <div className="text-sm font-bold text-[#102A43]">{assignment.technicianName}</div>
          <div className="text-[11px] text-[#60758A]">{assignment.specialty} • {assignment.technicianPhone}</div>
        </div>
        {assignment.taskProgress && <ProgressBadge progress={assignment.taskProgress} />}
      </div>
      <div className="mt-3 grid grid-cols-2 gap-2 text-[11px]">
        <div><span className="text-[#60758A]">Giao lúc: </span><b>{formatDateTime(assignment.assignedAt)}</b></div>
        <div><span className="text-[#60758A]">Lịch hẹn: </span><b>{formatDateTime(assignment.scheduledAt)}</b></div>
        {assignment.note && <div className="col-span-2"><span className="text-[#60758A]">Ghi chú giao việc: </span>{assignment.note}</div>}
      </div>
      {finished && (
        <div className={`mt-3 rounded-xl p-3 ${assignment.taskProgress === "Failed" ? "bg-rose-50" : "bg-[#EEF7F2]"}`}>
          <div className="font-bold text-[#102A43]">Kết quả: {assignment.result}</div>
          {assignment.failureReason && <div className="mt-0.5 text-rose-700">Lý do: {assignment.failureReason}</div>}
          <div className="mt-1 text-[11px] text-[#60758A]">
            Vật tư KTV đã ứng {assignment.materialCost != null ? formatMoney(assignment.materialCost) : "không khai"}
            {assignment.laborCost != null && <> • Nhân công {formatMoney(assignment.laborCost)}</>} • Hoàn thành {formatDateTime(assignment.completedAt)}
          </div>
        </div>
      )}
    </div>
  );
}
