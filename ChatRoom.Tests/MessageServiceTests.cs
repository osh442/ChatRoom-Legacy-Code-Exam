using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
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
            // Arrange
            int messagesBefore = await this.dbContext.Messages.CountAsync();
            int roomId = this.testDb.UniChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;

            // Act
            int messageId = await this.messageService.SaveMessageAsync(roomId, ownerId, "Hello from test");

            // Assert
            Assert.That(await this.dbContext.Messages.CountAsync(), Is.EqualTo(messagesBefore + 1));

            Message message = await this.dbContext.Messages.FindAsync(messageId);
            Assert.That(message, Is.Not.Null);
            Assert.That(message.Content, Is.EqualTo("Hello from test"));
            Assert.That(message.ChatRoomId, Is.EqualTo(roomId));
            Assert.That(message.OwnerId, Is.EqualTo(ownerId));
        }
    }
}
