namespace licos_fe.DTOs.Notification
{
    public class NotificationListResponse
    {
        public List<NotificationResponseDTO> Notifications { get; set; } = new();
        public int TotalCount { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
