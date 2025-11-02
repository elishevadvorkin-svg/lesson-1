using System.CommandLine;

var rootCommand = new RootCommand("root comand for files bundller CLI");
var BundlerCommand = new Command("bundle", "bundle code file to a singel file");


// אפשרות: שפות קוד שיכללו בקובץ המאוחד
var languageOption = new Option<string[]>(
    aliases: new[] { "--language", "-l" },
    description: "שפות הקוד שיכללו בקובץ המאוחד (או 'all' לכל הקבצים)")
{
    IsRequired = true,
    AllowMultipleArgumentsPerToken = true
};

// אפשרות: שם קובץ ה-bundle או נתיב מלא
var outputOption = new Option<FileInfo>(
    aliases: new [] { "--output", "-o" },
    description: "שם הקובץ המאוחד או נתיב מלא")
{
    IsRequired = true
};

// אפשרות מקור
var noteOption = new Option<bool>(
    aliases: new[] { "--note", "-n" },
    description: "האם להוסיף הערות עם מקור הקוד");

// אפשרות: סדר הקבצים - לפי שם או סוג
var sortOption = new Option<string>(
    aliases: new[] { "--sort", "-s" },
    getDefaultValue: () => "name",
    description: "סדר הקבצים: לפי שם (name) או לפי סוג (type)");

//וק שורות ריקות
var removeEmptyLinesOption = new Option<bool>(
    aliases: new[] { "--remove-empty-lines", "-r" },
    description: "האם למחוק שורות ריקות מהקוד");

// אפשרות: שם היוצר
var authorOption = new Option<string>(
    aliases: new[] { "--author", "-a" },
    description: "שם היוצר שיופיע בהערה בראש הקובץ");

rootCommand.Add(BundlerCommand);
BundlerCommand.AddOption(outputOption);
BundlerCommand.AddOption(languageOption);
BundlerCommand.AddOption(noteOption);
BundlerCommand.AddOption(sortOption);
BundlerCommand.AddOption(removeEmptyLinesOption);
BundlerCommand.AddOption(authorOption);
var createRspCommand = new Command("create-rsp", "יוצר קובץ תגובה עם פקודת bundle מוכנה");

createRspCommand.SetHandler(() =>
{
    // שפות קוד
    Console.WriteLine("📌 הכנס שפות קוד (לדוגמה: cs js py או all):");
    var languages = Console.ReadLine()?.Trim();
    var languageList = languages.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
    var languageArgs = string.Join(" ", languageList);
    if (string.IsNullOrWhiteSpace(languages))
    {
        Console.WriteLine("❌ חובה להזין לפחות שפה אחת או 'all'.");
        return;
    }

    // שם קובץ bundle
    Console.WriteLine("📁 הכנס שם קובץ bundle או נתיב מלא:");
    var output = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(output))
    {
        Console.WriteLine("❌ חובה להזין שם קובץ תקין.");
        return;
    }

    // הערות מקור
    Console.WriteLine("📝 האם להוסיף הערות מקור? (y/n):");
    var noteInput = Console.ReadLine()?.Trim().ToLower();
    if (noteInput != "y" && noteInput != "n")
    {
        Console.WriteLine("❌ יש להזין 'y' או 'n' בלבד.");
        return;
    }
    var note = noteInput == "y";

    // סדר הקבצים
    Console.WriteLine("🔠 סדר הקבצים (name/type):");
    var sort = Console.ReadLine()?.Trim().ToLower();
    if (sort != "name" && sort != "type")
    {
        Console.WriteLine("⚠️ ערך לא תקין. ברירת מחדל: name");
        sort = "name";
    }

    // מחיקת שורות ריקות
    Console.WriteLine("🧹 האם למחוק שורות ריקות? (y/n):");
    var removeInput = Console.ReadLine()?.Trim().ToLower();
    if (removeInput != "y" && removeInput != "n")
    {
        Console.WriteLine("❌ יש להזין 'y' או 'n' בלבד.");
        return;
    }
    var removeEmpty = removeInput == "y";

    // שם היוצר
    Console.WriteLine("👤 שם היוצר (או השאר ריק):");
    var author = Console.ReadLine()?.Trim();

    // בניית הפקודה
    var rspContent = $"--language {languageArgs} --output \"{output}\"";
    if (note) rspContent += " --note";
    rspContent += $" --sort {sort}";
    if (removeEmpty) rspContent += " --remove-empty-lines";
    if (!string.IsNullOrWhiteSpace(author)) rspContent += $" --author \"{author}\"";

    // שמירת הקובץ
    var rspFileName = "bundle.rsp";
    try
    {
        File.WriteAllText(rspFileName, rspContent);

        Console.WriteLine($"✅ קובץ תגובה נוצר בהצלחה: {rspFileName}");
        Console.WriteLine($"כעת ניתן להריץ: dotnet bundle @{rspFileName}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ שגיאה בשמירת הקובץ: {ex.Message}");
    }
});
rootCommand.Add(createRspCommand);
BundlerCommand.SetHandler((string[] languages, FileInfo output, bool note, string sort, bool removeEmptyLines, string author) =>
{
    var currentDir = Directory.GetCurrentDirectory();
    var allFiles = Directory.GetFiles(currentDir, "*.*", SearchOption.AllDirectories)
        .Where(f => !f.Contains("bin") && !f.Contains("obj") && !f.Contains("debug"));

    if (!(languages.Length == 1 && languages[0].ToLower() == "all"))
    {
        allFiles = allFiles.Where(f => languages.Any(lang => f.EndsWith($".{lang}", StringComparison.OrdinalIgnoreCase)));
    }

    if (sort == "type")
    {
        allFiles = allFiles.OrderBy(f => Path.GetExtension(f));
    }
    else
    {
        allFiles = allFiles.OrderBy(f => Path.GetFileName(f));
    }

    using var writer = new StreamWriter(output.FullName);

    if (!string.IsNullOrWhiteSpace(author))
    {
        writer.WriteLine($"// Author: {author}");
    }

    foreach (var file in allFiles)
    {
        if (note)
        {
            var relativePath = Path.GetRelativePath(currentDir, file);
            writer.WriteLine($"// Source: {relativePath}");
        }
        var lines = File.ReadAllLines(file);
        foreach (var line in lines)
        {
            if (removeEmptyLines && string.IsNullOrWhiteSpace(line)) continue;
            writer.WriteLine(line);
        }
        writer.WriteLine(); // רווח בין קבצים
    }

    Console.WriteLine($"✅ קובץ bundle נוצר בהצלחה: {output.FullName}");
    Console.WriteLine("🎉 כל הקבצים נארזו בהצלחה! בהצלחה בבדיקה ✨");

}, languageOption, outputOption, noteOption, sortOption, removeEmptyLinesOption, authorOption);


await rootCommand.InvokeAsync(args);