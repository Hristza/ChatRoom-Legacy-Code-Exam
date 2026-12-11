using ChatRoom.Data;
using ChatRoom.Tests.Common;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    public class UnitTestsBase
    {
        protected TestDb testDb;

        // Used by the services under test.
        protected ApplicationDbContext dbContext;

        // Used by the assertions, so that only changes saved to the database are visible.
        protected ApplicationDbContext assertContext;

        [SetUp]
        public void SetUpBase()
        {
            // Instantiate the testing db with a db context
            this.testDb = new TestDb();
            this.dbContext = testDb.CreateDbContext();
            this.assertContext = testDb.CreateDbContext();
        }

        [TearDown]
        public void TearDownBase()
        {
            this.dbContext.Dispose();
            this.assertContext.Dispose();
        }
    }
}
