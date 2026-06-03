
using HRMS2.Models;
using System.Linq;

namespace HRMS2.Extensions
{
    public static class ApprovalConfigExtensions
    {
        /// <summary>
        /// Returns valid JSON for ApproverT1Json.
        /// If empty, converts ApproverT1Roles CSV to JSON array.
        /// </summary>
        public static string ApproverT1RolesJsonOrComma(this ApprovalConfiguration config)
        {
            if (!string.IsNullOrWhiteSpace(config.ApproverT1Json))
                return config.ApproverT1Json;

            if (string.IsNullOrWhiteSpace(config.ApproverT1Roles))
                return "[]";

            // Convert CSV to JSON array with default Level = 0
            var roles = config.ApproverT1Roles
                .Split(',', System.StringSplitOptions.RemoveEmptyEntries)
                .Select(r => new { RoleID = int.Parse(r.Trim()), Level = 0 })
                .ToList();

            return System.Text.Json.JsonSerializer.Serialize(roles);
        }

        /// <summary>
        /// Returns valid JSON for ApproverT2Json.
        /// If empty, converts ApproverT2Roles CSV to JSON array.
        /// </summary>
        public static string ApproverT2RolesJsonOrComma(this ApprovalConfiguration config)
        {
            if (!string.IsNullOrWhiteSpace(config.ApproverT2Json))
                return config.ApproverT2Json;

            if (string.IsNullOrWhiteSpace(config.ApproverT2Roles))
                return "[]";

            var roles = config.ApproverT2Roles
                .Split(',', System.StringSplitOptions.RemoveEmptyEntries)
                .Select(r => new { RoleID = int.Parse(r.Trim()), Level = 0 })
                .ToList();

            return System.Text.Json.JsonSerializer.Serialize(roles);
        }
    }
}
