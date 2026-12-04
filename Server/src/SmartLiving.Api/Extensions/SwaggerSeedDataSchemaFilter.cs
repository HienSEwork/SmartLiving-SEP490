using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using SmartLiving.Api.Features.Auth;
using SmartLiving.Api.Features.MiniHouses;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SmartLiving.Api.Extensions;

/// <summary>
/// Injects seed data JSON examples into Swagger UI so developers can test Auth endpoints with 1-click.
/// </summary>
public sealed class SwaggerSeedDataSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type == typeof(LoginRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["email"] = new OpenApiString("hiennnce160354@fpt.edu.vn"),
                ["password"] = new OpenApiString("your-password"),
            };
            schema.Description = "Demo Accounts (password: see Report 6 (Software User Guides), section 2.3.7):\n" +
                                 "- hiennnce160354@fpt.edu.vn (OWNER)\n" +
                                 "- owner_01@smartliving.local .. owner_40@smartliving.local (40 OWNERS with MiniHouses & 1,000 Rooms)\n" +
                                 "- resident_001@smartliving.local .. resident_320@smartliving.local (320 RESIDENTS with Active Contracts & Occupancy)\n" +
                                 "- tech_01@smartliving.local .. tech_15@smartliving.local (15 TECHNICIANS)\n" +
                                 "- provider_01@smartliving.local .. provider_10@smartliving.local (10 SERVICE PROVIDERS)\n" +
                                 "- admin@smartliving.local (ADMIN)\n" +
                                 "- unverified@smartliving.local (Status: UNVERIFIED -> 403)\n" +
                                 "- locked@smartliving.local (Status: LOCKED -> 403)";
        }
        else if (context.Type == typeof(RegisterRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["fullName"] = new OpenApiString("Nguyễn Văn An"),
                ["email"] = new OpenApiString("newuser@smartliving.local"),
                ["phone"] = new OpenApiString("0901234567"),
                ["password"] = new OpenApiString("Example123"),
                ["confirmPassword"] = new OpenApiString("Example123"),
                ["role"] = new OpenApiString("OWNER"),
            };
            schema.Description = "Self-registrable roles: OWNER, RESIDENT, PROVIDER. Password must be >= 8 chars and contain letters and numbers.";
        }
        else if (context.Type == typeof(ForgotPasswordRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["email"] = new OpenApiString("hiennnce160354@fpt.edu.vn"),
            };
            schema.Description = "Generates and sends a 6-digit OTP to the registered email (expires in 5 minutes, 60s cooldown).";
        }
        else if (context.Type == typeof(VerifyResetOtpRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["email"] = new OpenApiString("hiennnce160354@fpt.edu.vn"),
                ["code"] = new OpenApiString("123456"),
            };
            schema.Description = "Verifies the 6-digit reset OTP without consuming it, allowing the reset password screen to proceed.";
        }
        else if (context.Type == typeof(ResetPasswordRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["email"] = new OpenApiString("hiennnce160354@fpt.edu.vn"),
                ["code"] = new OpenApiString("123456"),
                ["newPassword"] = new OpenApiString("NewPassword123"),
                ["confirmPassword"] = new OpenApiString("NewPassword123"),
            };
            schema.Description = "Consumes the OTP, updates the password hash, unlocks any temporary lockout, and revokes all active sessions.";
        }
        else if (context.Type == typeof(SendOtpRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["email"] = new OpenApiString("hiennnce160354@fpt.edu.vn"),
                ["purpose"] = new OpenApiString("EMAIL_VERIFICATION"),
            };
            schema.Description = "Issues and sends a 6-digit OTP code to the email. Purpose: 'EMAIL_VERIFICATION' or 'PASSWORD_RESET' (60s cooldown, 5 min expiry).";
        }
        else if (context.Type == typeof(VerifyEmailRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["email"] = new OpenApiString("unverified@smartliving.local"),
                ["code"] = new OpenApiString("123456"),
            };
            schema.Description = "Verifies the 6-digit email confirmation OTP, marks EmailVerifiedAt, and transitions account from UNVERIFIED to ACTIVE.";
        }
        else if (context.Type == typeof(ChangePasswordRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["currentPassword"] = new OpenApiString("your-password"),
                ["newPassword"] = new OpenApiString("NewPassword@456"),
                ["confirmPassword"] = new OpenApiString("NewPassword@456"),
            };
            schema.Description = "Requires authenticated Bearer token. Verifies current password, updates to new password, revokes all other active device sessions, and returns a fresh session.";
        }
        else if (context.Type == typeof(CreateMiniHouseRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["name"] = new OpenApiString("SmartLiving Eco House Cần Thơ"),
                ["address"] = new OpenApiString("123 Đường 30 Tháng 4, Xuân Khánh"),
                ["ward"] = new OpenApiString("Xuân Khánh"),
                ["district"] = new OpenApiString("Ninh Kiều"),
                ["city"] = new OpenApiString("Cần Thơ"),
                ["latitude"] = new OpenApiDouble(10.0299),
                ["longitude"] = new OpenApiDouble(105.7706),
                ["description"] = new OpenApiString("Toà nhà mini sinh thái hiện đại, trang bị năng lượng mặt trời và hệ thống quản lý phòng thông minh."),
            };
            schema.Description = "Tạo toà nhà Mini-House mới. Yêu cầu Bearer token của Owner hoặc Admin.";
        }
        else if (context.Type == typeof(UpdateMiniHouseRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["name"] = new OpenApiString("SmartLiving Eco House Cần Thơ (Cập nhật)"),
                ["address"] = new OpenApiString("123 Đường 30 Tháng 4, Xuân Khánh"),
                ["ward"] = new OpenApiString("Xuân Khánh"),
                ["district"] = new OpenApiString("Ninh Kiều"),
                ["city"] = new OpenApiString("Cần Thơ"),
                ["latitude"] = new OpenApiDouble(10.0299),
                ["longitude"] = new OpenApiDouble(105.7706),
                ["description"] = new OpenApiString("Toà nhà mini sinh thái đã nâng cấp thêm sân thượng và hệ thống camera 24/7."),
            };
            schema.Description = "Cập nhật thông tin toà nhà Mini-House. Chỉ Owner sở hữu toà nhà hoặc Admin mới có quyền cập nhật.";
        }
        else if (context.Type == typeof(UploadDocumentRequest))
        {
            schema.Example = new OpenApiObject
            {
                ["kind"] = new OpenApiString("Ownership"),
                ["fileUrl"] = new OpenApiString("https://storage.smartliving.local/documents/so-do-nha-tro.pdf"),
            };
            schema.Description = "Đính kèm tài liệu pháp lý cho toà nhà. Kind có thể là: 'Ownership', 'BusinessLicense', 'FireSafety', 'Other'.";
        }
    }
}



