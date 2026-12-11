using System.Collections.Generic;

namespace ChatRoom.Services.Models.ChatRoom
{
    public class UserFormModel
    {
        public int Id { get; set; }

        public string RoomName { get; set; }

        public ICollection<RoomUserModel> Users { get; set; } = new List<RoomUserModel>();
    }
}
