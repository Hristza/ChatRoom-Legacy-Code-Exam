using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private const int InvalidRoomId = 999;

        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            this.dbContext.Messages.AddRange(
                new Message
                {
                    Content = "First",
                    ChatRoomId = this.testDb.LondonChatRoom.Id,
                    OwnerId = this.testDb.GuestUser.Id,
                },
                new Message
                {
                    Content = "Second",
                    ChatRoomId = this.testDb.LondonChatRoom.Id,
                    OwnerId = this.testDb.GuestUserTwo.Id,
                },
                new Message
                {
                    Content = "In another room",
                    ChatRoomId = this.testDb.UniChatRoom.Id,
                    OwnerId = this.testDb.GuestUser.Id,
                });
            await this.dbContext.SaveChangesAsync();

            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(details, Is.Not.Null);
            Assert.That(details.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(
                details.Members,
                Is.EquivalentTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(
                details.Messages.Select(m => m.Owner),
                Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
        }

        [Test]
        public async Task Test_GetChatDetails_InvalidRoom_ReturnsNull()
        {
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(InvalidRoomId, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsCorrectInfo()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(room, Is.Not.Null);
            Assert.That(room.Id, Is.EqualTo(this.testDb.UniChatRoom.Id));
            Assert.That(room.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetChatRoom_InvalidRoom_ReturnsNull()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(InvalidRoomId);

            Assert.That(room, Is.Null);
        }

        [Test]
        public async Task Test_Exists_ReturnsTrueOnlyForExistingRoom()
        {
            bool existing = await this.chatService.ExistsAsync(this.testDb.LondonChatRoom.Id);
            bool missing = await this.chatService.ExistsAsync(InvalidRoomId);

            Assert.That(existing, Is.True);
            Assert.That(missing, Is.False);
        }

        [Test]
        public async Task Test_IsMember_ReturnsTrueOnlyForRoomMembers()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            bool member = await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUserTwo.Id);
            bool notMember = await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id);
            bool invalidRoom = await this.chatService.IsMemberAsync(InvalidRoomId, this.testDb.GuestUser.Id);

            Assert.That(member, Is.True);
            Assert.That(notMember, Is.False);
            Assert.That(invalidRoom, Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            int roomsBefore = await this.assertContext.ChatRooms.CountAsync();

            int roomId = await this.chatService.SaveChatRoomAsync("New room", this.testDb.UserMaria.Id);

            Data.ChatRoom room = await this.assertContext.ChatRooms
                .Include(c => c.Members)
                .SingleOrDefaultAsync(c => c.Id == roomId);

            Assert.That(await this.assertContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));
            Assert.That(room, Is.Not.Null);
            Assert.That(room.Name, Is.EqualTo("New room"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.UserMaria.Id));
            Assert.That(room.Members.Select(m => m.ChatUserId), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            bool deleted = await this.chatService.DeleteChatRoomAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(deleted, Is.True);
            Assert.That(
                await this.assertContext.ChatRooms.Select(c => c.Id).ToListAsync(),
                Is.EqualTo(new[] { this.testDb.UniChatRoom.Id }));
        }

        [Test]
        public async Task Test_DeleteChatRoom_InvalidRoom_ChangesNothing()
        {
            int roomsBefore = await this.assertContext.ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(InvalidRoomId);

            Assert.That(deleted, Is.False);
            Assert.That(await this.assertContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            bool edited = await this.chatService.EditChatRoomAsync(this.testDb.LondonChatRoom.Id, "Renamed room");

            Data.ChatRoom editedRoom = await this.assertContext.ChatRooms.FindAsync(this.testDb.LondonChatRoom.Id);
            Data.ChatRoom otherRoom = await this.assertContext.ChatRooms.FindAsync(this.testDb.UniChatRoom.Id);

            Assert.That(edited, Is.True);
            Assert.That(editedRoom.Name, Is.EqualTo("Renamed room"));
            Assert.That(editedRoom.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(otherRoom.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
        }

        [Test]
        public async Task Test_EditChatRoom_InvalidRoom_ChangesNothing()
        {
            bool edited = await this.chatService.EditChatRoomAsync(InvalidRoomId, "Renamed room");

            Assert.That(edited, Is.False);
            Assert.That(await this.assertContext.ChatRooms.AnyAsync(c => c.Name == "Renamed room"), Is.False);
        }
    }
}
