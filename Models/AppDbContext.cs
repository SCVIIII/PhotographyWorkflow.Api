//using Microsoft.EntityFrameworkCore;

//namespace PhotographyWorkflow.Api.Models
//{
//    // DbContext 就像是数据库的“总配电柜”，负责分配和管理所有数据表
//    public class AppDbContext : DbContext
//    {
//        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
//        {
//        }

//        // 把你的 PhotoSelection 类注册为一张名为 Selections 的表
//        public DbSet<PhotoSelection> Selections { get; set; }

//        // 配置数据库的一些细节
//        protected override void OnModelCreating(ModelBuilder modelBuilder)
//        {
//            // 这里可以针对表结构做更精细的控制
//            modelBuilder.Entity<PhotoSelection>().HasKey(p => p.Id);
//        }

//        // 💡 施工点：新增相册管理表，用于记录客户信息、有效期和交付链接
//        public DbSet<Album> Albums { get; set; }
//    }

//}
using Microsoft.EntityFrameworkCore;

namespace PhotographyWorkflow.Api.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // 💡 施工点：将相册表挂载到数据库上下文中
        // 这样你才能通过 db.Albums 来进行增删改查
        public DbSet<Album> Albums { get; set; }

        // 如果未来有“客户选片”记录表，也在这里添加
        // public DbSet<SelectionRecord> Selections { get; set; }
    }
}
