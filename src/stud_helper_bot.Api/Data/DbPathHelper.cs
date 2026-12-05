namespace stud_helper_bot.Api.Data;

public static class DbPathHelper
{
	public static string GetDatabasePath()
	{
		var currentDir = new DirectoryInfo(AppContext.BaseDirectory);

		while (currentDir != null && !File.Exists(Path.Combine(currentDir.FullName, "stud_helper_bot.Api.csproj")))
		{
			currentDir = currentDir.Parent;
		}

		var baseFolder = currentDir?.FullName ?? AppContext.BaseDirectory;
		var dataFolder = Path.Combine(baseFolder, "Data");
		Directory.CreateDirectory(dataFolder);

		return Path.Combine(dataFolder, "stud_helper.db");
	}

	public static string GetConnectionString()
	{
		return $"Data Source={GetDatabasePath()}";
	}
}