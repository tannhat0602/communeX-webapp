namespace CommuneX.Models.Chat
{
    public class ChatShellVm
    {
        public string Title { get; set; } = "Chat";
        // "room" | "dm"
        public string Mode { get; set; } = "room";
        // RoomId (room) hoặc ThreadId (dm)
        public int TargetId { get; set; }
        // "/chatHub" (room) hoặc "/directHub" (dm)
        public string HubUrl { get; set; } = "/chatHub";

        // JSON: mảng message đã serialize sẵn
        public string HistoryJson { get; set; } = "[]";

        // info user hiện tại
        public string MeId { get; set; } = "";
        public string MeName { get; set; } = "";
        public string MeEmail { get; set; } = "";

        // Voice message (ghi âm + upload)
        public bool EnableVoice { get; set; } = false;

        // ===== NEW: Voice room trực tiếp =====

        // "text" | "voice" | "dm"
        public string RoomType { get; set; } = "text";

        // Có hiển thị thanh join voice hay không
        public bool EnableVoiceCall { get; set; } = false;

        // Hub dùng cho voice call (để sau này đổi path vẫn đơn giản)
        public string VoiceHubUrl { get; set; } = "/voiceHub";
    }
}
