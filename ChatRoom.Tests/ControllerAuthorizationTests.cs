using System.Security.Claims;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.WebApp.Controllers;
using ChatRoom.WebApp.Models.Message;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

using Moq;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ControllerAuthorizationTests : UnitTestsBase
    {
        private const int InvalidRoomId = 999;

        private ChatRoomController chatRoomController;
        private MessagesController messagesController;

        [SetUp]
        public void SetUp()
        {
            ChatService chatService = new ChatService(this.dbContext);

            this.chatRoomController = new ChatRoomController(chatService, new UserService(this.dbContext));
            this.messagesController = new MessagesController(chatService, new MessageService(this.dbContext));
        }

        [TearDown]
        public void TearDown()
        {
            this.chatRoomController.Dispose();
            this.messagesController.Dispose();
        }

        [Test]
        public async Task Test_MembershipPages_ForNonOwner_ReturnUnauthorized()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUserTwo);
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.chatRoomController.AddUser(roomId), Is.InstanceOf<UnauthorizedResult>());
            Assert.That(await this.chatRoomController.RemoveUser(roomId), Is.InstanceOf<UnauthorizedResult>());
        }

        [Test]
        public async Task Test_MembershipPages_ForInvalidRoom_ReturnNotFound()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUser);

            Assert.That(await this.chatRoomController.AddUser(InvalidRoomId), Is.InstanceOf<NotFoundResult>());
            Assert.That(await this.chatRoomController.RemoveUser(InvalidRoomId), Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task Test_AddUser_ByNonOwner_ReturnsUnauthorizedAndAddsNobody()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUserTwo);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await this.chatRoomController.AddUser(this.testDb.UserMaria.Id, model);

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(await this.IsLondonMemberAsync(this.testDb.UserMaria), Is.False);
        }

        [Test]
        public async Task Test_RemoveUser_ByNonOwner_ReturnsUnauthorizedAndRemovesNobody()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUserTwo);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await this.chatRoomController.RemoveUser(this.testDb.GuestUser.Id, model);

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(await this.IsLondonMemberAsync(this.testDb.GuestUser), Is.True);
        }

        [Test]
        public async Task Test_AddUser_ByOwner_AddsAndRedirectsToTheRoom()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUser);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await this.chatRoomController.AddUser(this.testDb.UserMaria.Id, model);

            AssertRedirect(result, "Details", "id", this.testDb.LondonChatRoom.Id);
            Assert.That(await this.IsLondonMemberAsync(this.testDb.UserMaria), Is.True);
        }

        [Test]
        public async Task Test_RemoveUser_ByOwner_RemovesAndRedirectsToTheRoom()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUser);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await this.chatRoomController.RemoveUser(this.testDb.GuestUserTwo.Id, model);

            AssertRedirect(result, "Details", "id", this.testDb.LondonChatRoom.Id);
            Assert.That(await this.IsLondonMemberAsync(this.testDb.GuestUserTwo), Is.False);
        }

        [Test]
        public async Task Test_AddUser_ExistingMember_ShowsErrorOnTheForm()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUser);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await this.chatRoomController.AddUser(this.testDb.GuestUserTwo.Id, model);

            AssertRedirect(result, "AddUser", "chatRoomId", this.testDb.LondonChatRoom.Id);
            Assert.That(this.chatRoomController.TempData["Error"], Is.Not.Null);
        }

        [Test]
        public async Task Test_AddUser_InvalidUser_ReturnsNotFound()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUser);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await this.chatRoomController.AddUser("missing-user", model);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task Test_EditAndDelete_ByNonOwner_ReturnUnauthorizedAndKeepTheRoom()
        {
            this.LogIn(this.chatRoomController, this.testDb.GuestUserTwo);
            int roomId = this.testDb.LondonChatRoom.Id;

            IActionResult edit = await this.chatRoomController
                .Edit(roomId, new WebApp.Models.ChatRoom.ChatRoomFormModel { Name = "Renamed room" });
            IActionResult delete = await this.chatRoomController
                .Delete(new ChatRoomModel { Id = roomId, OwnerId = this.testDb.GuestUserTwo.Id });

            Data.ChatRoom room = await this.assertContext.ChatRooms.FindAsync(roomId);

            Assert.That(edit, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(delete, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(room, Is.Not.Null);
            Assert.That(room.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
        }

        [Test]
        public async Task Test_Details_ForNonMember_ReturnsUnauthorized()
        {
            this.LogIn(this.chatRoomController, this.testDb.UserMaria);

            IActionResult result = await this.chatRoomController.Details(this.testDb.LondonChatRoom.Id);

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
        }

        [Test]
        public async Task Test_CreateMessage_ByNonMember_ReturnsUnauthorizedAndSavesNothing()
        {
            this.LogIn(this.messagesController, this.testDb.UserMaria);

            IActionResult result = await this.messagesController
                .Create(this.testDb.LondonChatRoom.Id, new MessageFormModel { NewMessage = "Hello" });

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(await this.assertContext.Messages.AnyAsync(), Is.False);
        }

        [Test]
        public async Task Test_CreateMessage_InvalidRoom_ReturnsNotFound()
        {
            this.LogIn(this.messagesController, this.testDb.GuestUser);

            IActionResult result = await this.messagesController
                .Create(InvalidRoomId, new MessageFormModel { NewMessage = "Hello" });

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        private static void AssertRedirect(IActionResult result, string action, string routeKey, int routeValue)
        {
            RedirectToActionResult redirect = result as RedirectToActionResult;

            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect.ActionName, Is.EqualTo(action));
            Assert.That(redirect.RouteValues[routeKey], Is.EqualTo(routeValue));
        }

        private void LogIn(Controller controller, ChatUser user)
        {
            ClaimsIdentity identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, user.Id) }, "Test");
            DefaultHttpContext httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };

            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        }

        private async Task<bool> IsLondonMemberAsync(ChatUser user)
        {
            return await this.assertContext.ChatRoomsUsers.AnyAsync(cu =>
                cu.ChatRoomId == this.testDb.LondonChatRoom.Id && cu.ChatUserId == user.Id);
        }
    }
}
