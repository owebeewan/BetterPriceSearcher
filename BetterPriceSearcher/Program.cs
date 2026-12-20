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
chromeOptions.AddArgument("--headless=new");

using var chrome = new ChromeDriver(service, chromeOptions, commandTimeout: TimeSpan.FromMinutes(3));
// Scope cleanup to this run's `chromedriver.exe` (and its child `chrome.exe` processes).
using var processManager = new ProcessManager(service.ProcessId);
DomNavigation.SetBrowserSize(chrome, chromeOptions);

chrome.Url = "https://www.royalcaribbean.com/room-selection/type-and-subtype?groupId=LE08FLL-1526021002&packageCode=LE08D143&sailDate=2026-11-28&country=USA&selectedCurrencyCode=USD&shipCode=LE&cabinClassType=OUTSIDE&roomIndex=0&r0a=2&r0c=0&r0b=n&r0r=n&r0s=n&r0q=n&r0t=n&r0d=OUTSIDE&r0D=y&rgVisited=true&r0C=y&r0l=369666380";

try
{
    Console.WriteLine("Starting cruise scraping...");
    var oceanViewPrice = ScrapePrices(chrome);
    if (oceanViewPrice >= 2100)
    {
        return;
    }

    var emailBody = $"New lower price on Legend of the Seas: ${oceanViewPrice}";
    emailBody += $"\n\nCheck it out here: {chrome.Url}";
    emailBody += $"\n\nCall RC at: 800.398.9819";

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
