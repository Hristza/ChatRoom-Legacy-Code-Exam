namespace ChatRoom.Services.Models.ChatRoom
{
    public class RoomUserModel
    {
        public string Id { get; init; }

        public string UserName { get; init; }

        public bool IsOwner { get; init; }
    }
}
