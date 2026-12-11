using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class UserServiceTests : UnitTestsBase
    {
        private const int InvalidRoomId = 999;
        private const string InvalidUserId = "missing-user";

        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            ICollection<RoomUserModel> users = await this.userService
                .GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_GetUsersToAdd_AfterAddingUser_NoLongerReturnsTheUser()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            await this.userService.AddUserToRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(await this.userService.GetUsersToAddAsync(roomId), Is.Empty);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(
                await this.GetMemberIdsAsync(this.testDb.LondonChatRoom.Id),
                Is.EquivalentTo(new[]
                {
                    this.testDb.GuestUser.Id,
                    this.testDb.GuestUserTwo.Id,
                    this.testDb.UserMaria.Id,
                }));
            Assert.That(
                await this.GetMemberIdsAsync(this.testDb.UniChatRoom.Id),
                Does.Not.Contain(this.testDb.UserMaria.Id));
        }

        [Test]
        public async Task Test_AddUserToRoom_ExistingMember_DoesNotDuplicate()
        {
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        [Test]
        public async Task Test_AddUserToRoom_ByNonOwner_ChangesNothing()
        {
            // GuestUserTwo is a member of the room, but does not own it.
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotRoomOwner));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidRoom_ChangesNothing()
        {
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                InvalidRoomId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.RoomNotFound));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        [TestCase(InvalidUserId)]
        [TestCase(null)]
        public async Task Test_AddUserToRoom_InvalidUser_ChangesNothing(string userId)
        {
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, userId, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.UserNotFound));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            ICollection<RoomUserModel> users = await this.userService
                .GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(
                users.Select(u => u.Id),
                Is.EquivalentTo(new[] { this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id }));
            Assert.That(
                users.Where(u => u.IsOwner).Select(u => u.Id),
                Is.EqualTo(new[] { this.testDb.GuestUser.Id }));
        }

        [Test]
        public async Task Test_GetUsersToRemove_InvalidRoom_ReturnsEmptyList()
        {
            Assert.That(await this.userService.GetUsersToRemoveAsync(InvalidRoomId), Is.Empty);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(
                await this.GetMemberIdsAsync(this.testDb.LondonChatRoom.Id),
                Is.EqualTo(new[] { this.testDb.GuestUser.Id }));
            Assert.That(
                await this.GetMemberIdsAsync(this.testDb.UniChatRoom.Id),
                Does.Contain(this.testDb.GuestUserTwo.Id));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_Owner_ChangesNothing()
        {
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.OwnerCannotBeRemoved));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NotMember_ChangesNothing()
        {
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_AlreadyRemovedByAnotherRequest_ReturnsNotMember()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string userId = this.testDb.GuestUserTwo.Id;

            // The service has the membership loaded while another request deletes it.
            await this.dbContext.ChatRoomsUsers.FindAsync(roomId, userId);
            this.assertContext.ChatRoomsUsers.Remove(
                await this.assertContext.ChatRoomsUsers.FindAsync(roomId, userId));
            await this.assertContext.SaveChangesAsync();

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, userId, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
            Assert.That(await this.GetMemberIdsAsync(roomId), Is.EqualTo(new[] { this.testDb.GuestUser.Id }));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_ByNonOwner_ChangesNothing()
        {
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotRoomOwner));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_InvalidRoom_ChangesNothing()
        {
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                InvalidRoomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.RoomNotFound));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        [TestCase(InvalidUserId)]
        [TestCase(null)]
        public async Task Test_RemoveUserFromRoom_InvalidUser_ChangesNothing(string userId)
        {
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, userId, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.UserNotFound));
            await this.AssertMembershipsAreUnchangedAsync();
        }

        private async Task<List<string>> GetMemberIdsAsync(int chatRoomId)
        {
            return await this.assertContext.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == chatRoomId)
                .Select(cu => cu.ChatUserId)
                .ToListAsync();
        }

        private async Task AssertMembershipsAreUnchangedAsync()
        {
            string[] initialMembers = { this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id };

            Assert.That(await this.assertContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(4));
            Assert.That(
                await this.GetMemberIdsAsync(this.testDb.LondonChatRoom.Id),
                Is.EquivalentTo(initialMembers));
            Assert.That(
                await this.GetMemberIdsAsync(this.testDb.UniChatRoom.Id),
                Is.EquivalentTo(initialMembers));
        }
    }
}
