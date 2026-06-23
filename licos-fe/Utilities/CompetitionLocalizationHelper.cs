using System;
using System.Collections.Generic;

namespace licos_fe.Utilities
{
    public static class CompetitionLocalizationHelper
    {
        private static readonly Dictionary<string, string> StatusTranslations = new(StringComparer.OrdinalIgnoreCase)
        {
            { "DRAFT", "Bản nháp" },
            { "PENDING_MENTOR_REVIEW", "Chờ Mentor duyệt" },
            { "REJECTED", "Bị từ chối" },
            { "PUBLISHED", "Đã công bố" },
            { "OPEN", "Đang mở" },
            { "REGISTRATION_OPEN", "Đang mở đăng ký" },
            { "SUBMISSION_OPEN", "Đang mở nộp bài" },
            { "JUDGING", "Đang chấm điểm" },
            { "AWARDING", "Đang trao giải" },
            { "AWARDED", "Đã trao giải" },
            { "RESULTS_PUBLISHED", "Đã công bố kết quả" },
            { "APPEAL_OPEN", "Đang mở phúc khảo" },
            { "ONGOING", "Đang diễn ra" },
            { "CANCELLED", "Đã hủy" },
            { "PAUSED", "Tạm dừng" },
            { "CLOSED", "Đã đóng" },
            { "READY", "Sẵn sàng" },
            { "SUSPENDED", "Tạm hoãn" },
            { "ARCHIVED", "Lưu trữ" }
        };

        private static readonly Dictionary<string, string> ParticipationModeTranslations = new(StringComparer.OrdinalIgnoreCase)
        {
            { "INDIVIDUAL", "Cá nhân" },
            { "TEAM", "Đội nhóm" },
            { "BOTH", "Cả hai" }
        };

        private static readonly Dictionary<string, string> EvaluationModeTranslations = new(StringComparer.OrdinalIgnoreCase)
        {
            { "AUTO", "Tự động" },
            { "MANUAL", "Thủ công" },
            { "HYBRID", "Hỗn hợp" }
        };

        private static readonly Dictionary<string, string> FundingSourceTranslations = new(StringComparer.OrdinalIgnoreCase)
        {
            { "SPONSOR", "Nhà tài trợ" },
            { "INTERNAL", "Nội bộ" },
            { "COMMUNITY", "Cộng đồng" }
        };

        public static string TranslateStatus(string? code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "N/A";
            return StatusTranslations.TryGetValue(code, out var translated) ? translated : code;
        }

        public static string TranslateParticipationMode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "N/A";
            return ParticipationModeTranslations.TryGetValue(code, out var translated) ? translated : code;
        }

        public static string TranslateEvaluationMode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "N/A";
            return EvaluationModeTranslations.TryGetValue(code, out var translated) ? translated : code;
        }

        public static string TranslateFundingSource(string? code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "N/A";
            return FundingSourceTranslations.TryGetValue(code, out var translated) ? translated : code;
        }

        public static string GetStatusBadgeClass(string? code)
        {
            return code?.ToUpper() switch
            {
                "DRAFT" => "text-bg-secondary",
                "PENDING_MENTOR_REVIEW" => "text-bg-warning",
                "REJECTED" => "text-bg-danger",
                "PUBLISHED" => "text-bg-success",
                "REGISTRATION_OPEN" => "text-bg-primary",
                "ONGOING" => "text-bg-success",
                "AWARDED" => "text-bg-success",
                "CLOSED" => "text-bg-dark",
                "READY" => "text-bg-info",
                _ => "text-bg-info"
            };
        }
    }
}
