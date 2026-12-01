using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<bool> ExistsAsync(int chatRoomId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId);

        Task<bool> DeleteChatRoomAsync(int chatRoomId);

        Task<bool> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model);
    }
}
