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
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            // Arrange
            Data.ChatRoom room = this.testDb.LondonChatRoom;
            this.dbContext.Messages.AddRange(
                new Message { Content = "First", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUserTwo.Id });
            await this.dbContext.SaveChangesAsync();

            // Act
            ChatRoomViewModel result = await this.chatService
                .GetChatDetailsAsync(room.Id, this.testDb.GuestUserTwo.Id);

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(room.Id));
            Assert.That(result.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(result.CurrentUser, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(result.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(result.Messages.Last().Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(result.Members, Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.UserName,
                this.testDb.GuestUserTwo.UserName,
            }));
        }

        [Test]
        public async Task Test_GetChatDetails_InvalidRoom_ReturnsNull()
        {
            ChatRoomViewModel result = await this.chatService
                .GetChatDetailsAsync(-1, this.testDb.GuestUser.Id);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task Test_IsMember_ReturnsCorrectResult()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUser.Id), Is.True);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.False);
            Assert.That(await this.chatService.ExistsAsync(roomId), Is.True);
            Assert.That(await this.chatService.ExistsAsync(-1), Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "New Test Room" };

            // Act
            int newId = await this.chatService.SaveChatRoomAsync(model, this.testDb.UserMaria.Id);

            // Assert
            Assert.That(await this.dbContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));

            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(newId);
            Assert.That(room, Is.Not.Null);
            Assert.That(room.Name, Is.EqualTo(model.Name));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.UserMaria.Id));

            // The owner automatically becomes a member of the room
            bool ownerIsMember = await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == newId && cu.ChatUserId == this.testDb.UserMaria.Id);
            Assert.That(ownerIsMember, Is.True);
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.Add(new Message
            {
                Content = "To be deleted",
                ChatRoomId = roomId,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            // Act
            bool deleted = await this.chatService.DeleteChatRoomAsync(roomId);

            // Assert
            Assert.That(deleted, Is.True);
            Assert.That(await this.dbContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore - 1));
            Assert.That(await this.dbContext.ChatRooms.AnyAsync(c => c.Id == roomId), Is.False);
            Assert.That(await this.dbContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId), Is.False);
            Assert.That(await this.dbContext.Messages.AnyAsync(m => m.ChatRoomId == roomId), Is.False);
        }

        [Test]
        public async Task Test_DeleteChatRoom_InvalidRoom_ReturnsFalse()
        {
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(-1);

            Assert.That(deleted, Is.False);
            Assert.That(await this.dbContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.UniChatRoom.Id;
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "Edited Room Name" };

            // Act
            bool edited = await this.chatService.EditChatRoomAsync(roomId, model);

            // Assert
            Assert.That(edited, Is.True);

            ChatRoomModel room = await this.chatService.GetChatRoomAsync(roomId);
            Assert.That(room.Name, Is.EqualTo(model.Name));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_EditChatRoom_InvalidRoom_ReturnsFalse()
        {
            bool edited = await this.chatService
                .EditChatRoomAsync(-1, new ChatRoomFormModel { Name = "Nope" });

            Assert.That(edited, Is.False);
        }
    }
}
