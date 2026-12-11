using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            await this.messageService.SaveMessageAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, "Hello London");

            Message message = await this.assertContext.Messages.SingleAsync();

            Assert.That(message.Content, Is.EqualTo("Hello London"));
            Assert.That(message.ChatRoomId, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(message.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
        }
    }
}
