using System.Text;
using BetterPriceSearcher;
using Common;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using SeleniumExtras.WaitHelpers;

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

chrome.Url = "https://www.royalcaribbean.com/cruises?search=destination:BAHAM,CARIB|nights:6~8|ship:LE|startDate:2026-11-01~2026-11-30&itineraryPanel=LE08FLL-1526021002&country=USA";

try
{
    Console.WriteLine("Starting cruise scraping...");
    var oceanViewPrice = ScrapePrices(chrome);
    if (oceanViewPrice >= 2209)
    {
        return;
    }

    var emailBody = $"New lower price on Legend of the Seas: ${oceanViewPrice}";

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
    var button = chrome.WaitForElement(By.CssSelector("[data-testid='book-now-button-OUTSIDE']"));
    button.ClickIt(chrome);
    var wait = new WebDriverWait(chrome, TimeSpan.FromSeconds(30));
    wait.Until(ExpectedConditions.StalenessOf(button));
    var continueButton = chrome.WaitForElement(By.CssSelector("[data-testid='funnel-footer-cta-btn']"));
    continueButton.ClickIt(chrome);
    wait.Until(ExpectedConditions.StalenessOf(continueButton));
    //var oceanViewElement = chrome.WaitForElement(By.Id("N1-content"));
    //var priceElement = oceanViewElement.WaitForElement(By.CssSelector("[data-testid='main-price-amount']"), chrome);
    //var price = priceElement.Text;

    var priceText = GetRoomPrice("Ocean View", chrome);
    var price = ParsePrice(priceText);

    return price;
}

static string GetRoomPrice(string roomName, ChromeDriver chrome)
{
    var card = chrome.FindElement(
        By.XPath($"//div[@data-stateroom-card='true'][.//h3[@data-testid='card-title' and normalize-space()='{roomName}']]")
    );

    return card.FindElement(
        By.CssSelector("[data-testid='main-price-amount']")
    ).Text;
}

static int ParsePrice(string priceText)
{
    return int.Parse(
        priceText.Replace("$", "")
                 .Replace(",", "")
                 .Trim()
    );
}

static Options GetOptions(string filename = @".\RciCredentials.txt")
{
    var targetFileName = FileCommon.CopyFileToCurrentDirectory(filename);
    if (string.IsNullOrWhiteSpace(targetFileName) || !File.Exists(targetFileName))
        throw new InvalidOperationException($"Credentials file not found or could not be copied: {filename}");

    var creds = File.ReadAllLines(targetFileName);
    if (creds.Length < 3)
        throw new InvalidOperationException($"Credentials file {targetFileName} is invalid. Expected at least 3 lines.");

    return new Options
    {
        Username = creds[0].Split("=").Last().Trim(),       // username
        Password = creds[1].Trim(),
        Email = creds[2].Split("=").Last().Trim(),          // personal email address
    };
}
