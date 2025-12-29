using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FCG_Payment.Data
{
    public class PagamentosDbContextFactory : IDesignTimeDbContextFactory<PagamentosDbContext>
    {
        public PagamentosDbContext CreateDbContext(string[] args)
        {
            var cs = Environment.GetEnvironmentVariable("SQL_MIGRATIONS_CONNECTION");

            if (string.IsNullOrWhiteSpace(cs) && args is not null)
            {
                var arg = args.FirstOrDefault(a => a.StartsWith("--connection", StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(arg))
                {
                    var split = arg.Split('=', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    if (split.Length == 2)
                        cs = split[1];
                }
            }

            if (string.IsNullOrWhiteSpace(cs))
            {
                throw new InvalidOperationException("No connection string provided. Set SQL_MIGRATIONS_CONNECTION env var or pass --connection=<value>.");
            }

            var builder = new DbContextOptionsBuilder<PagamentosDbContext>();
            builder.UseSqlServer(cs);
            return new PagamentosDbContext(builder.Options);
        }
    }
}
