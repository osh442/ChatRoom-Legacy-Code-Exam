using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        private Task<int> MembershipCountAsync(int roomId)
            => this.dbContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == roomId);

        private Task<bool> IsMemberAsync(int roomId, string userId)
            => this.dbContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId && cu.ChatUserId == userId);

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel result = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            // Assert: only Maria is not a member of the London room
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(result.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(result.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(result.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_GetUsersToAdd_InvalidRoom_ReturnsNull()
        {
            Assert.That(await this.userService.GetUsersToAddAsync(-1), Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            int before = await this.MembershipCountAsync(roomId);

            // Act
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.MembershipCountAsync(roomId), Is.EqualTo(before + 1));
            Assert.That(await this.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.True);

            UserFormModel toAdd = await this.userService.GetUsersToAddAsync(roomId);
            Assert.That(toAdd.Users, Is.Empty);
        }

        [Test]
        public async Task Test_AddUserToRoom_DuplicateMembership_IsRejected()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int before = await this.MembershipCountAsync(roomId);

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That(await this.MembershipCountAsync(roomId), Is.EqualTo(before));
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwner_IsRejected()
        {
            // GuestUserTwo is a member, but not the owner, of the London room
            int roomId = this.testDb.LondonChatRoom.Id;
            int before = await this.MembershipCountAsync(roomId);

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.MembershipCountAsync(roomId), Is.EqualTo(before));
            Assert.That(await this.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidRoomOrUser_IsRejected()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int before = await this.MembershipCountAsync(roomId);

            MembershipResult invalidRoom = await this.userService
                .AddUserToRoomAsync(-1, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);
            MembershipResult invalidUser = await this.userService
                .AddUserToRoomAsync(roomId, "no-such-user", this.testDb.GuestUser.Id);

            Assert.That(invalidRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(invalidUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.MembershipCountAsync(roomId), Is.EqualTo(before));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel result = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            // Assert: members except the owner (GuestUser)
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(result.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(result.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
        }

        [Test]
        public async Task Test_GetUsersToRemove_InvalidRoom_ReturnsNull()
        {
            Assert.That(await this.userService.GetUsersToRemoveAsync(-1), Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            int before = await this.MembershipCountAsync(roomId);

            // Act
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.MembershipCountAsync(roomId), Is.EqualTo(before - 1));
            Assert.That(await this.IsMemberAsync(roomId, this.testDb.GuestUserTwo.Id), Is.False);

            // Membership in the other room is untouched
            Assert.That(await this.IsMemberAsync(this.testDb.UniChatRoom.Id, this.testDb.GuestUserTwo.Id), Is.True);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwner_IsRejected()
        {
            // GuestUser is a member, but not the owner, of the Uni room
            int roomId = this.testDb.UniChatRoom.Id;
            int before = await this.MembershipCountAsync(roomId);

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.MembershipCountAsync(roomId), Is.EqualTo(before));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_InvalidCases_AreRejected()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            int before = await this.MembershipCountAsync(roomId);

            Assert.That(
                await this.userService.RemoveUserFromRoomAsync(-1, this.testDb.GuestUserTwo.Id, ownerId),
                Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(
                await this.userService.RemoveUserFromRoomAsync(roomId, "no-such-user", ownerId),
                Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(
                await this.userService.RemoveUserFromRoomAsync(roomId, this.testDb.UserMaria.Id, ownerId),
                Is.EqualTo(MembershipResult.NotMember));
            Assert.That(
                await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, ownerId),
                Is.EqualTo(MembershipResult.CannotRemoveOwner));

            Assert.That(await this.MembershipCountAsync(roomId), Is.EqualTo(before));
        }
    }
}
