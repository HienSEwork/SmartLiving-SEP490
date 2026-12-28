export interface ServiceReview {
  id: string; serviceId: string; reviewerName: string; rating: number; comment: string | null;
  replyText: string | null; repliedAt: string | null; status: "Visible" | "Hidden"; createdAt: string; updatedAt: string; imageIds: string[];
}
/** The average stays null until the service has enough visible reviews. */
export interface ServiceReviewList { summary: { count: number; average: number | null }; items: ServiceReview[] }
export interface HiddenReview { review: ServiceReview; reason: string | null; hiddenAt: string | null }
export type ReviewStatus = "Visible" | "Hidden" | "Withdrawn";
export interface AdminReview {
  id: string; serviceId: string; serviceName: string; reviewerName: string; rating: number; comment: string | null;
  replyText: string | null; status: ReviewStatus; createdAt: string; reportCount: number; imageIds: string[];
}
export type ContactChannel = "Call" | "Chat";
export type ReportStatus = "Open" | "Upheld" | "Dismissed";
export interface ReviewReport {
  id: string; reviewId: string; serviceId: string; serviceName: string; rating: number; comment: string | null;
  replyText: string | null; reviewStatus: string; reason: string; status: ReportStatus; createdAt: string;
  resolvedBy: string | null; resolvedAt: string | null; resolveNote: string | null; imageIds: string[];
}
export interface OwnService { id: string; name: string; publishStatus: string }
export class ServiceReviewError extends Error { constructor(message: string, public status: number, public field?: string) { super(message); } }
