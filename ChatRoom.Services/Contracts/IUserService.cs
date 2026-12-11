using System.Collections.Generic;
using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IUserService
    {
        Task<ICollection<RoomUserModel>> GetUsersToAddAsync(int chatRoomId);

        Task<ICollection<RoomUserModel>> GetUsersToRemoveAsync(int chatRoomId);

        Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId);

        Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId);
    }
}
