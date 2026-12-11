namespace ChatRoom.Services.Models.ChatRoom
{
    public enum MembershipResult
    {
        Success,
        RoomNotFound,
        NotRoomOwner,
        UserNotFound,
        AlreadyMember,
        NotMember,
        OwnerCannotBeRemoved,
    }
}
