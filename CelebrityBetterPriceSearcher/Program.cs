using System.Text;
using Common;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

var internetAvailable = await NetworkHelper.WaitForInternetAsync();
if (!internetAvailable.IsAvailable)
{
    throw new HttpRequestException("No internet connectivity detected. Aborting.");
}

var emailSubject = "Legend of the Seas Price Alert";

var opts = GetOptions(".\\EmailCredentials.txt");

// process snapshot to delete newly created chrome processes after the program is done
var service = ChromeDriverService.CreateDefaultService();
var chromeOptions = DomNavigation.SetChromeOptions();
//chromeOptions.AddArgument("--headless=new");

using var chrome = new ChromeDriver(service, chromeOptions, commandTimeout: TimeSpan.FromMinutes(3));
// Scope cleanup to this run's `chromedriver.exe` (and its child `chrome.exe` processes).
using var processManager = new ProcessManager(service.ProcessId);
DomNavigation.SetBrowserSize(chrome, chromeOptions);

chrome.Url = "https://www.celebritycruises.com/room-selection/type-and-subtype?groupId=EQ10BCN-2975580146&country=USA&cabinClassType=CONCIERGE&category=C&selectedCurrencyCode=USD&packageCode=EQ10M403&sailDate=2027-09-18&shipCode=EQ&ro...\r\n";

try
{
    Console.WriteLine("Starting cruise scraping...");
    var conciergePrice = ScrapePrices(chrome);
    // I paid 2430 but 2675 is the listed price without discounts
    if (conciergePrice >= 2675)
    {
        return;
    }

    var emailBody = $"New lower price on Celebrity Equinox: ${conciergePrice}";
    emailBody += $"\n\nCheck it out here: {chrome.Url}";
    emailBody += $"\n\nCall Celebrity at: 800.556.8209";

    await GraphMailer.SendEmailNotificationAsync(opts.Email, emailSubject, emailBody);
    //    await Mailer.SendEmailNotificationAsync(opts.SmtpHost, opts.SmtpPort, opts.Email, opts.SmtpPass, emailSubject, emailBody);
}
catch (Exception e)
{
    string? path = null;
    try
    {
        path = FileCommon.CaptureScreenShotAndDom(chrome);
    }
    catch (Exception captureEx)
    {
        Console.WriteLine("Failed to capture screenshot: " + captureEx.Message);
    }

    emailSubject = "Error in Legend of the Seas Scraper";
    var errorBuilder = new StringBuilder();
    errorBuilder.AppendLine(e.Message.Replace("\"", " "));
    errorBuilder.AppendLine(e.ToString());
    var emailBody = errorBuilder.ToString();

    await GraphMailer.SendEmailErrorAsync(emailSubject, path ?? string.Empty, emailBody);
}

static int ScrapePrices(ChromeDriver chrome)
{
    //var button = chrome.WaitForElement(By.CssSelector("[data-testid='book-now-button-OUTSIDE']"));
    //button.ClickIt(chrome);
    //var wait = new WebDriverWait(chrome, TimeSpan.FromSeconds(30));
    //wait.Until(ExpectedConditions.StalenessOf(button));
    //var continueButton = chrome.WaitForElement(By.CssSelector("[data-testid='funnel-footer-cta-btn']"));
    //continueButton.ClickIt(chrome);
    //wait.Until(ExpectedConditions.StalenessOf(continueButton));
    var oceanViewElement = chrome.WaitForElement(By.Id("N1-content"));
    //var priceElement = oceanViewElement.WaitForElement(By.CssSelector("[data-testid='main-price-amount']"), chrome);
    //var price = priceElement.Text;

    var priceText = GetRoomPrice(chrome);
    var price = ParsePrice(priceText);

    return price;
}

static string GetRoomPrice(ChromeDriver chrome)
{
    var priceElement = chrome.WaitForElement(
        By.CssSelector("[data-testid='room-card-CP'] [data-testid='main-price-amount']"))
        ?? throw new NoSuchElementException("Price for room-card-CP was not found.");

    return priceElement.Text;
}

static int ParsePrice(string priceText)
{
    return int.Parse(
        priceText.Replace("$", "")
                 .Replace(",", "")
                 .Trim()
    );
}

static Options GetOptions(string filename = @".\EmailCredentials.txt")
{
    //    var targetFileName = FileCommon.CopyFileToCurrentDirectory(filename);
    if (string.IsNullOrWhiteSpace(filename) || !File.Exists(filename))
        throw new InvalidOperationException($"Credentials file not found or could not be copied: {filename} at path {Environment.CurrentDirectory}");

    var creds = File.ReadAllLines(filename);
    if (creds.Length < 3)
        throw new InvalidOperationException($"Credentials file {filename} is invalid at path {Environment.CurrentDirectory}. Expected at least 3 lines.");

    return new Options
    {
        Username = creds[0].Split("=").Last().Trim(),       // username
        Password = creds[1].Trim(),
        Email = creds[2].Split("=").Last().Trim(),          // personal email address
    };
}
