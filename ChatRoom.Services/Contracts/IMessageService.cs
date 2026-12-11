using System.Threading.Tasks;

namespace ChatRoom.Services.Contracts
{
    public interface IMessageService
    {
        Task SaveMessageAsync(int chatRoomId, string ownerId, string content);
    }
}
