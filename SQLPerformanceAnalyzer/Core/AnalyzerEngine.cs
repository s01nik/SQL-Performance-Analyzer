using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace SQLPerformanceAnalyzer.Core
{
    public class QueryStats
    {
        public int TablesCount { get; set; }
        public int JoinsCount { get; set; }
        public string Complexity { get; set; } 
    }

    public class AntiPatternRule
    {
        public string Code { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Recommendation { get; set; }
        public double Penalty { get; set; }
        public string Regex { get; set; }
    }

    public class AnalysisResult
    {
        public double Score { get; set; }
        public List<AntiPatternRule> FoundIssues { get; set; } = new List<AntiPatternRule>();
        public bool IsValidSyntax { get; set; }
        public List<string> SyntaxErrors { get; set; } = new List<string>();
        public QueryStats Stats { get; set; }
    }

    public class SqlAnalyzer
    {
        private List<AntiPatternRule> _rules;

        public SqlAnalyzer()
        {
            _rules = new List<AntiPatternRule>
            {
                new AntiPatternRule { Code = "APX1090", Title = "Avoid SELECT *", Description = "Loading all columns increases I/O.", Recommendation = "Specify column names.", Penalty = 0.15, Regex = @"(?i)SELECT\s+\*" },
                new AntiPatternRule { Code = "APX1096", Title = "Comparison with NULL", Description = "Operator '=' doesn't work with NULL.", Recommendation = "Use 'IS NULL'.", Penalty = 0.15, Regex = @"(?i)=\s*NULL|<>\s*NULL" },
                new AntiPatternRule { Code = "APX1130", Title = "Not Equal Operator", Description = "Negative operators often ignore indexes.", Recommendation = "Use positive logic.", Penalty = 0.10, Regex = @"!=|<>" },
                new AntiPatternRule { Code = "APX1145", Title = "Wildcard at Start", Description = "'%' at the start of LIKE is slow.", Recommendation = "Avoid leading wildcards.", Penalty = 0.20, Regex = @"(?i)LIKE\s+['""]%" },
                new AntiPatternRule { Code = "APX1173", Title = "NOT IN in WHERE", Description = "NOT IN is slow with NULLs.", Recommendation = "Use NOT EXISTS.", Penalty = 0.10, Regex = @"(?i)NOT\s+IN\s*\(" },
                new AntiPatternRule { Code = "APX1278", Title = "Incorrect COUNT", Description = "COUNT(col) is slower than COUNT(*).", Recommendation = "Use COUNT(*).", Penalty = 0.05, Regex = @"(?i)COUNT\s*\(\s*[a-z0-9_]+\s*\)" },
                new AntiPatternRule { Code = "APX1091", Title = "TOP without ORDER BY", Description = "Result will be unpredictable.", Recommendation = "Add ORDER BY.", Penalty = 0.10, Regex = @"(?i)SELECT\s+TOP|LIMIT" },
                new AntiPatternRule { Code = "APX1193", Title = "IN Predicate", Description = "Large IN lists are inefficient.", Recommendation = "Use EXISTS.", Penalty = 0.05, Regex = @"(?i)\s+IN\s*\(" },
                new AntiPatternRule { Code = "APX1197", Title = "OR Operator", Description = "OR can lead to full table scans.", Recommendation = "Try UNION.", Penalty = 0.10, Regex = @"(?i)\s+OR\s+" }
            };
        }

        public AnalysisResult Analyze(string query)
        {
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-US");
            var result = new AnalysisResult();
            string normalized = query.Trim().ToUpper();

            if (string.IsNullOrWhiteSpace(normalized)) return result;

            if (!Regex.IsMatch(normalized, @"^(SELECT|INSERT|UPDATE|DELETE|CREATE|DROP|ALTER|WITH|USE|DECLARE|BEGIN)"))
            {
                result.Score = 0;
                result.IsValidSyntax = false;
                result.SyntaxErrors.Add("Validation Error: Not a valid SQL command.");
                return result;
            }

            var parser = new TSql150Parser(true);
            using (var reader = new StringReader(query))
            {
                var fragment = parser.Parse(reader, out var errors);
                if (errors.Count > 0)
                {
                    result.IsValidSyntax = false;
                    result.Score = 0;
                    foreach (var err in errors) result.SyntaxErrors.Add($"Line {err.Line}: {err.Message}");
                    return result;
                }
            }
            result.IsValidSyntax = true;

            int complexity = Regex.Matches(normalized, @"\b(WHERE|AND|OR|HAVING|CASE|UNION|IF)\b").Count + 1;
            result.Stats = new QueryStats
            {
                TablesCount = Regex.Matches(normalized, @"FROM\s+\w+").Count,
                JoinsCount = Regex.Matches(normalized, @"JOIN").Count,
                Complexity = complexity <= 3 ? "Low" : (complexity <= 7 ? "Medium" : "High")
            };

            double totalPenalty = 0;
            string singleLine = normalized.Replace("\n", " ").Replace("\r", " ");
            foreach (var rule in _rules)
            {
                if (Regex.IsMatch(singleLine, rule.Regex))
                {
                    if (rule.Code == "APX1091" && singleLine.Contains("ORDER BY")) continue;
                    result.FoundIssues.Add(rule);
                    totalPenalty += rule.Penalty;
                }
            }
            result.Score = Math.Round(Math.Max(0, 1 - totalPenalty) * 100, 0);
            return result;
        }
    }
}