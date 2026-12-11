using System;

using ChatRoom.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Tests.Common
{
    public class TestDb
    {
        private string uniqueDbName;

        public TestDb()
        {
            this.uniqueDbName = $"ChatRoom-TestDb-{Guid.NewGuid()}";
            this.SeedDatabase();
        }

        public ChatUser GuestUser { get; private set; } = null!;

        public ChatUser GuestUserTwo { get; private set; } = null!;

        public ChatUser UserMaria { get; private set; } = null!;

        public Data.ChatRoom LondonChatRoom { get; private set; } = null!;

        public Data.ChatRoom UniChatRoom { get; private set; } = null!;

        public ApplicationDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            
            optionsBuilder.UseInMemoryDatabase(uniqueDbName);

            return new ApplicationDbContext(optionsBuilder.Options, false);
        }

        private void SeedDatabase()
        {
            using ApplicationDbContext dbContext = this.CreateDbContext();

            this.GuestUser = CreateUser("guest");
            this.GuestUserTwo = CreateUser("guestTwo");
            this.UserMaria = CreateUser("maria");
            dbContext.AddRange(this.GuestUser, this.GuestUserTwo, this.UserMaria);

            // GuestUser has LondonChatRoom
            this.LondonChatRoom = new Data.ChatRoom
            {
                Id = 1,
                Name = "Our Journey to London",
                OwnerId = this.GuestUser.Id,
            };
            dbContext.Add(this.LondonChatRoom);

            // GuestUserTwo has UniChatRoom
            this.UniChatRoom = new Data.ChatRoom
            {
                Id = 2,
                Name = "Informatics University Group",
                OwnerId = this.GuestUserTwo.Id,
            };
            dbContext.Add(this.UniChatRoom);

            dbContext.AddRange(new ChatRoomUser
            {
                ChatRoomId = this.LondonChatRoom.Id,
                ChatUserId = this.GuestUser.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.LondonChatRoom.Id,
                ChatUserId = this.GuestUserTwo.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.UniChatRoom.Id,
                ChatUserId = this.GuestUser.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.UniChatRoom.Id,
                ChatUserId = this.GuestUserTwo.Id,
            });

            dbContext.SaveChanges();
        }

        private static ChatUser CreateUser(string userName)
        {
            string email = $"{userName}@mail.com";
            ChatUser user = new ChatUser
            {
                UserName = userName,
                NormalizedUserName = userName.ToUpperInvariant(),
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
            };
            user.PasswordHash = new PasswordHasher<ChatUser>().HashPassword(user, userName);

            return user;
        }
    }
}
