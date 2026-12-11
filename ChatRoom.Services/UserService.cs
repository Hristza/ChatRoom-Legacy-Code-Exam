using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<ICollection<RoomUserModel>> GetUsersToAddAsync(int chatRoomId)
        {
            return await this.dbContext.Users
                .Where(u => !u.IsMemberOf.Any(m => m.ChatRoomId == chatRoomId))
                .OrderBy(u => u.UserName)
                .Select(u => new RoomUserModel
                {
                    Id = u.Id,
                    UserName = u.UserName,
                })
                .ToListAsync();
        }

        public async Task<ICollection<RoomUserModel>> GetUsersToRemoveAsync(int chatRoomId)
        {
            return await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .SelectMany(c => c.Members, (c, m) => new RoomUserModel
                {
                    Id = m.ChatUserId,
                    UserName = m.ChatUser.UserName,
                    IsOwner = m.ChatUserId == c.OwnerId,
                })
                .OrderBy(u => u.UserName)
                .ToListAsync();
        }

        public async Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult validation = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (validation != MembershipResult.Success)
            {
                return validation;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers.FindAsync(chatRoomId, userId);
            if (membership != null)
            {
                return MembershipResult.AlreadyMember;
            }

            this.dbContext.ChatRoomsUsers.Add(new ChatRoomUser
            {
                ChatRoomId = chatRoomId,
                ChatUserId = userId,
            });

            try
            {
                await this.dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // A simultaneous request, such as a double click, may have added the same user first.
                bool isAlreadyAdded = await this.dbContext.ChatRoomsUsers
                    .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

                if (!isAlreadyAdded)
                {
                    throw;
                }

                return MembershipResult.AlreadyMember;
            }

            return MembershipResult.Success;
        }

        public async Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult validation = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (validation != MembershipResult.Success)
            {
                return validation;
            }

            // Only the owner gets this far, so this is an attempt to leave the room without an owner.
            if (userId == currentUserId)
            {
                return MembershipResult.OwnerCannotBeRemoved;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers.FindAsync(chatRoomId, userId);
            if (membership == null)
            {
                return MembershipResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);

            try
            {
                await this.dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // A simultaneous request has already removed the same user.
                return MembershipResult.NotMember;
            }

            return MembershipResult.Success;
        }

        private async Task<MembershipResult> ValidateAsync(int chatRoomId, string userId, string currentUserId)
        {
            string ownerId = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.OwnerId)
                .SingleOrDefaultAsync();

            if (ownerId == null)
            {
                return MembershipResult.RoomNotFound;
            }

            if (ownerId != currentUserId)
            {
                return MembershipResult.NotRoomOwner;
            }

            bool userExists = await this.dbContext.Users.AnyAsync(u => u.Id == userId);

            return userExists ? MembershipResult.Success : MembershipResult.UserNotFound;
        }
    }
}
