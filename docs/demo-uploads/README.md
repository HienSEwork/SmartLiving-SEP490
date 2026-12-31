# Tệp mẫu để kiểm thử upload

Mọi tệp ở đây là **dữ liệu giả định**: tên "NGUYỄN VĂN MẪU", số 000000000001, trên mỗi trang có dấu
"MẪU THỬ NGHIỆM – KHÔNG CÓ GIÁ TRỊ PHÁP LÝ". Không dùng ngoài việc kiểm thử SmartLiving.

Quy tắc BR-08: loại tệp được xác định từ **nội dung**, không theo tên hay đuôi tệp. Server (`Common/FileSignature.cs`)
và web (`shared/lib/fileType.ts`) cùng kiểm tra: phần đầu tệp (JPEG, PNG + IHDR, WebP + VP8, `%PDF-`) và phần kết
(PNG có IEND, PDF có `%%EOF`). Tệp lưu trên server lấy đuôi theo loại thật, không theo tên người dùng đặt.

## Tệp hợp lệ (phải tải lên được)

| Tệp | Dùng ở màn hình | Loại |
|---|---|---|
| `cccd_mat_truoc.jpg`, `cccd_mat_sau.jpg`, `cccd_mat_truoc.png` | Hồ sơ cá nhân → Giấy tờ tùy thân (CCCD) | JPEG / PNG |
| `ho_chieu.pdf` | Giấy tờ tùy thân (Hộ chiếu) | PDF |
| `the_sinh_vien.png` | Giấy tờ tùy thân (Thẻ sinh viên) | PNG |
| `giay_chung_nhan_quyen_su_dung_dat.pdf`, `so_do_chup_anh.jpg` | Nhà trọ → Tài liệu pháp lý (Quyền sở hữu) | PDF / JPEG |
| `giay_phep_kinh_doanh.pdf` | Tài liệu pháp lý (Giấy phép kinh doanh) | PDF |
| `bien_ban_pccc.pdf` | Tài liệu pháp lý (PCCC) | PDF |
| `bien_lai_chuyen_khoan.png` / `.jpg` / `.pdf` | Cư dân → Báo thanh toán (biên lai) | PNG / JPEG / PDF |
| `anh_dai_dien.jpg`, `anh_dai_dien.webp` | Hồ sơ → Đổi ảnh đại diện (≤ 2 MB) | JPEG / WebP |
| `may_lanh_bao_loi.jpg`, `voi_nuoc_ri.png` | Báo sửa chữa, Chẩn đoán AI | JPEG / PNG |
| `da_sua_xong.webp` | Kỹ thuật viên → Cập nhật tiến độ / Hoàn thành | WebP |

## Tệp phải bị từ chối (`khong-hop-le/`)

| Tệp | Là gì | Kết quả mong đợi |
|---|---|---|
| `van_ban_doi_duoi.jpg` | Văn bản thường đổi đuôi .jpg | Từ chối ở mọi màn hình |
| `trang_web_doi_duoi.png` | Trang HTML có script, đổi đuôi .png | Từ chối ở mọi màn hình |
| `chuong_trinh_doi_duoi.pdf` | Đầu tệp giả chương trình Windows (MZ), đổi đuôi .pdf | Từ chối ở mọi màn hình |
| `pdf_gia_mao_dau_tep.pdf` | Chỉ có `%PDF-` ở đầu, phần còn lại là HTML | Từ chối ở mọi màn hình |
| `anh_bi_cat_cut.png` | Ảnh PNG bị cắt mất nửa sau | Từ chối ở mọi màn hình |
| `pdf_that_doi_duoi_thanh.jpg` | PDF thật nhưng đặt tên .jpg | Từ chối ở màn hình chỉ nhận ảnh (ảnh đại diện, sửa chữa, AI). Tài liệu nhà trọ, CCCD và biên lai nhận PDF nên **chấp nhận**, và lưu thành `.pdf` |
| `anh_qua_lon_hon_10MB.jpg` | Ảnh JPEG thật, khoảng 10,4 MB | Từ chối vì quá dung lượng (ảnh đại diện 2 MB, CCCD/biên lai/sửa chữa/AI 5 MB, tài liệu nhà trọ 10 MB) |

Màn hình web báo lỗi trước khi gửi ("Tệp không đúng định dạng (có thể đã bị đổi đuôi)…"). Nếu gọi API trực tiếp,
server trả 400 (`INVALID_FILE_TYPE` cho tài liệu nhà trọ, `MSG03` cho ảnh đại diện, giấy tờ và biên lai, lỗi ảnh cho
sửa chữa và AI).
