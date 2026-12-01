using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.WebApp.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class ChatRoomController : Controller
    {
        private readonly IChatService chatService;
        private readonly IUserService userService;

        public ChatRoomController(IChatService chatService, IUserService userService)
        {
            this.chatService = chatService;
            this.userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (!await this.chatService.ExistsAsync(id))
            {
                return this.NotFound();
            }

            string currentUserId = this.User.Id();
            if (!await this.chatService.IsMemberAsync(id, currentUserId))
            {
                return this.Unauthorized();
            }

            ChatRoomViewModel model = await this.chatService.GetChatDetailsAsync(id, currentUserId);

            return this.View(model);
        }

        [HttpGet]
        public IActionResult Create()
            => this.View(new ChatRoomFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChatRoomFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            await this.chatService.SaveChatRoomAsync(model, this.User.Id());

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(id);
            if (room == null)
            {
                return this.NotFound();
            }

            if (this.User.Id() != room.OwnerId)
            {
                return this.Unauthorized();
            }

            return this.View(room);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(ChatRoomModel model)
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(model.Id);
            if (room == null)
            {
                return this.NotFound();
            }

            if (this.User.Id() != room.OwnerId)
            {
                return this.Unauthorized();
            }

            await this.chatService.DeleteChatRoomAsync(room.Id);

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(id);
            if (room == null)
            {
                return this.NotFound();
            }

            if (this.User.Id() != room.OwnerId)
            {
                return this.Unauthorized();
            }

            return this.View(new ChatRoomFormModel { Name = room.Name });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ChatRoomFormModel model)
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(id);
            if (room == null)
            {
                return this.NotFound();
            }

            if (this.User.Id() != room.OwnerId)
            {
                return this.Unauthorized();
            }

            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            await this.chatService.EditChatRoomAsync(id, model);

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> AddUser(int chatRoomId)
        {
            IActionResult denied = await this.CheckOwnerAsync(chatRoomId);
            if (denied != null)
            {
                return denied;
            }

            return this.View(await this.userService.GetUsersToAddAsync(chatRoomId));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUser(string userId, UserFormModel model)
        {
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(model.Id, userId, this.User.Id());

            return this.MembershipResponse(result, model.Id);
        }

        [HttpGet]
        public async Task<IActionResult> RemoveUser(int chatRoomId)
        {
            IActionResult denied = await this.CheckOwnerAsync(chatRoomId);
            if (denied != null)
            {
                return denied;
            }

            return this.View(await this.userService.GetUsersToRemoveAsync(chatRoomId));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveUser(string userId, UserFormModel model)
        {
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(model.Id, userId, this.User.Id());

            return this.MembershipResponse(result, model.Id);
        }

        private async Task<IActionResult> CheckOwnerAsync(int chatRoomId)
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(chatRoomId);
            if (room == null)
            {
                return this.NotFound();
            }

            if (this.User.Id() != room.OwnerId)
            {
                return this.Unauthorized();
            }

            return null;
        }

        private IActionResult MembershipResponse(MembershipResult result, int chatRoomId)
            => result switch
            {
                MembershipResult.Success => this.RedirectToAction(nameof(this.Details), new { id = chatRoomId }),
                MembershipResult.RoomNotFound or MembershipResult.UserNotFound => this.NotFound(),
                MembershipResult.NotOwner => this.Unauthorized(),
                _ => this.BadRequest(),
            };
    }
}
