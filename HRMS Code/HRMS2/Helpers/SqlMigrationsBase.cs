using Microsoft.EntityFrameworkCore.Migrations;

namespace HRMS2.Helpers
{
    public abstract class SqlMigrationsBase : Migration
    {
        internal static void ApplyAllSqlScripts(MigrationBuilder migrationBuilder)
        {
            var sqlFiles = SqlScriptLoader.GetAllEmbeddedSql();

            foreach (var file in sqlFiles)
            {
                string sql = SqlScriptLoader.LoadSql(file);

                if (!string.IsNullOrWhiteSpace(sql))
                {
                    migrationBuilder.Sql(sql);
                }
            }
        }

        // Update the migration by addign this function [ApplyAllSqlScripts]
        //protected override void Up(MigrationBuilder migrationBuilder)
        //{

            //Helpers.SqlMigrationsBase.ApplyAllSqlScripts(migrationBuilder); // auto applies all SQL
        //}
    }
}
