using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<bool> ExistsAsync(int chatRoomId)
        {
            return await this.dbContext.ChatRooms.AnyAsync(c => c.Id == chatRoomId);
        }

        public async Task<bool> IsMemberAsync(int chatRoomId, string userId)
        {
            return await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
        }

        public async Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId)
        {
            return await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    OwnerId = c.OwnerId,
                    Owner = c.Owner.UserName,
                })
                .SingleOrDefaultAsync();
        }

        public async Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId)
        {
            // Split query: a single one would multiply every message by every member.
            return await this.dbContext.ChatRooms
                .AsSplitQuery()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomViewModel
                {
                    Id = c.Id,
                    CurrentUser = this.dbContext.Users
                        .Where(u => u.Id == currentUserId)
                        .Select(u => u.UserName)
                        .FirstOrDefault(),
                    OwnerId = c.OwnerId,
                    Messages = c.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageViewModel
                        {
                            Content = m.Content,
                            Owner = m.Owner.UserName,
                        })
                        .ToList(),
                    Members = c.Members
                        .OrderBy(m => m.ChatUser.UserName)
                        .Select(m => m.ChatUser.UserName)
                        .ToList(),
                })
                .SingleOrDefaultAsync();
        }

        public async Task<int> SaveChatRoomAsync(string name, string ownerId)
        {
            Data.ChatRoom room = new Data.ChatRoom
            {
                Name = name,
                OwnerId = ownerId,
            };

            room.Members.Add(new ChatRoomUser { ChatUserId = ownerId });

            this.dbContext.ChatRooms.Add(room);
            await this.dbContext.SaveChangesAsync();

            return room.Id;
        }

        public async Task<bool> EditChatRoomAsync(int chatRoomId, string name)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return false;
            }

            room.Name = name;
            await this.dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteChatRoomAsync(int chatRoomId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return false;
            }

            this.dbContext.ChatRooms.Remove(room);
            await this.dbContext.SaveChangesAsync();

            return true;
        }
    }
}
