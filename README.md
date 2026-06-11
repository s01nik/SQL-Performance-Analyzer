# SQL Performance Analyzer

Desktop application for static SQL query analysis and performance evaluation.

## Overview

SQL Performance Analyzer is a Windows Forms application developed in C# and .NET Framework.

The application analyzes SQL queries, detects common performance anti-patterns, validates SQL syntax, calculates a quality score, and provides recommendations for optimization.

The project was developed as a bachelor's qualification project.

## Features

- SQL syntax validation using Microsoft ScriptDom
- Detection of SQL anti-patterns
- Performance scoring system (0–100%)
- Query complexity estimation
- SQLite database for analysis history
- PDF report generation using iTextSharp
- Custom Gauge visualization control
- Quality trend analytics graph
- Local offline processing

## Implemented Anti-Patterns

- Avoid SELECT *
- Comparison with NULL
- NOT IN usage
- TOP without ORDER BY
- Leading wildcard in LIKE
- Incorrect COUNT()
- OR operator usage
- IN predicate overuse
- Not Equal Operator

## Technologies

- C#
- .NET Framework
- Windows Forms
- SQLite
- Regular Expressions
- Microsoft.SqlServer.TransactSql.ScriptDom
- iTextSharp

## Screenshots

### Main Window

![Main Window](Docs/Screenshots/main-window.png)

### Analysis Result

![Analysis Result](Docs/Screenshots/analysis-result.png)

### Quality Graph

![Quality Graph](Docs/Screenshots/quality-graph.png)

### Analysis History

![History](Docs/Screenshots/history.png)

## Project Structure

```text
Core/
 ├─ AnalyzerEngine.cs
 └─ SqlGauge.cs

Data/
 └─ DatabaseManager.cs

Form1.cs
Program.cs
```

## Author

Mykyta Poliakov
Software Engineering Student
NTU "KhPI"
