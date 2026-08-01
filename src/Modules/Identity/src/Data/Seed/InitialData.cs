using Identity.Identity.Models;

namespace Identity.Data.Seed;

public static class InitialData
{
    public static List<User> Users { get; }

    static InitialData()
    {
        Users =
        [
            new User
            {
                Id = Guid.CreateVersion7(),
                FirstName = "Sam",
                LastName = "H",
                UserName = "samh",
                Email = "sam@test.com",
                SecurityStamp = Guid.NewGuid().ToString()
            },

            new User
            {
                Id = Guid.CreateVersion7(),
                FirstName = "Sam2",
                LastName = "H2",
                UserName = "samh2",
                Email = "sam2@test.com",
                SecurityStamp = Guid.NewGuid().ToString()
            }
        ];
    }
}