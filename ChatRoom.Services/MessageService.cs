using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;

namespace ChatRoom.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext dbContext;

        public MessageService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task SaveMessageAsync(int chatRoomId, string ownerId, string content)
        {
            Message message = new Message
            {
                Content = content,
                ChatRoomId = chatRoomId,
                OwnerId = ownerId,
            };

            this.dbContext.Messages.Add(message);
            await this.dbContext.SaveChangesAsync();
        }
    }
}
