using Draft_Buddy;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Linq;
using System;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;


namespace LoLScout
{
    public class MainForm : Form
    {
        private const int ChampionImageSize = 64;
        private const int CounterImageSize = 32;
        private const int Spacing = 10;

        private List<PictureBox> myTeamChamps = new();
        private List<List<PictureBox>> myTeamCounters = new();
        private List<PictureBox> enemyTeamChamps = new();
        private List<List<PictureBox>> enemyTeamCounters = new();
        private Dictionary<int, int> lastLockedInChampions = new();

        Image noIcon = Image.FromFile(@"C:\Users\guigu\source\repos\Draft Buddy\Draft Buddy\noIcon.jpg");



        public MainForm()
        {
            this.Text = "Draft Buddy";
            this.ClientSize = new Size(1024, 576);
            this.BackColor = Color.FromArgb(11, 19, 32);
            this.StartPosition = FormStartPosition.CenterScreen;
            InitializeChampionLayout();
        }
        private async Task<Image> LoadImageFromUrlAsync(string url)
        {
            using HttpClient client = new HttpClient();
            var stream = await client.GetStreamAsync(url);
            return Image.FromStream(stream);
        }


        private void InitializeChampionLayout()
        {
            for (int i = 0; i < 5; i++)
            {
                // My team champion
                var myChamp = CreatePictureBox(Spacing, Spacing + i * (ChampionImageSize + Spacing), ChampionImageSize, ChampionImageSize);
                this.Controls.Add(myChamp);
                myTeamChamps.Add(myChamp);

                // My team counters
                List<PictureBox> counterImages = new();
                for (int j = 0; j < 5; j++)
                {
                    var counter = CreatePictureBox(
                        Spacing + ChampionImageSize + Spacing + j * (CounterImageSize + Spacing),
                        Spacing + i * (ChampionImageSize + Spacing) + (ChampionImageSize - CounterImageSize) / 2,
                        CounterImageSize, CounterImageSize);
                    this.Controls.Add(counter);
                    counterImages.Add(counter);
                }
                myTeamCounters.Add(counterImages);

                // Enemy team champion
                var enemyChamp = CreatePictureBox(1024 - Spacing - ChampionImageSize,
                    Spacing + i * (ChampionImageSize + Spacing), ChampionImageSize, ChampionImageSize);
                this.Controls.Add(enemyChamp);
                enemyTeamChamps.Add(enemyChamp);

                // Enemy team counters
                List<PictureBox> enemyCounters = new();
                for (int j = 0; j < 5; j++)
                {
                    var counter = CreatePictureBox(
                        1024 - Spacing - ChampionImageSize - Spacing - (j + 1) * (CounterImageSize + Spacing),
                        Spacing + i * (ChampionImageSize + Spacing) + (ChampionImageSize - CounterImageSize) / 2,
                        CounterImageSize, CounterImageSize);
                    this.Controls.Add(counter);
                    enemyCounters.Add(counter);
                }
                enemyTeamCounters.Add(enemyCounters);
            }
        }

        private PictureBox CreatePictureBox(int x, int y, int width, int height)
        {
            return new PictureBox
            {
                Location = new Point(x, y),
                Size = new Size(width, height),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.StretchImage
                
            };
        }

        // Sample method to update the champions and counters
        public void UpdateChampionImage(int index, bool isMyTeam, Image champImage, List<Image> counterImages)
        {
            if (isMyTeam)
            {
                myTeamChamps[index].Image = champImage;
                for (int i = 0; i < counterImages.Count && i < 5; i++)
                    myTeamCounters[index][i].Image = counterImages[i];
                for (int i = counterImages.Count(); i < 5; i++)
                {
                    myTeamCounters[index][i].Image = noIcon; 
                }
            }
            else
            {
                enemyTeamChamps[index].Image = champImage;
                for (int i = 0; i < counterImages.Count && i < 5; i++)
                    enemyTeamCounters[index][i].Image = counterImages[i];
                for (int i = counterImages.Count(); i < 5; i++)
                {
                    enemyTeamCounters[index][i].Image = noIcon;
                }
            }
        }



        public static (string password, string port) GetLockfileInfo()
            {
                string lockfilePath = @"C:\Riot Games\League of Legends\lockfile";

                if (!File.Exists(lockfilePath))
                    throw new FileNotFoundException("Lockfile not found.", lockfilePath);

                try
                {
                    using (FileStream fs = new FileStream(lockfilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (StreamReader reader = new StreamReader(fs))
                    {
                        string content = reader.ReadToEnd().Trim();
                        string[] parts = content.Split(':');

                        if (parts.Length < 5)
                            throw new FormatException("Lockfile content is not in expected format.");

                        string password = parts[3];
                        string port = parts[2];

                        return (password, port);
                    }
                }
                catch (IOException ioEx)
                {
                    throw new IOException($"Error reading lockfile: {ioEx.Message}", ioEx);
                }
            }

        public async Task<JObject> GetChampSelectSessionAsync(string port, string password)
        {
            // Create HttpClientHandler to ignore SSL certificate errors
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };

            using (var client = new HttpClient(handler))
            {
                string url = $"https://127.0.0.1:{port}/lol-champ-select/v1/session";

                // Prepare basic auth header
                var authToken = Encoding.ASCII.GetBytes($"riot:{password}");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authToken));

                // Make GET request
                var response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();
                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    Console.WriteLine("404 - Not Found");
                    if (lastLockedInChampions != null)
                    {
                        lastLockedInChampions.Clear();
                    }

                }

                // Read JSON content
                var jsonString = await response.Content.ReadAsStringAsync();
                return JObject.Parse(jsonString);
            }
        }
        public static async Task<Dictionary<int, string>> getIdToName()
        {



            using HttpClient client = new HttpClient();
            var response = await client.GetStringAsync("https://ddragon.leagueoflegends.com/api/versions.json");

            
            var version = JsonSerializer.Deserialize<string[]>(response)[0]; //get the newest version
            var champData = await client.GetStringAsync($"https://ddragon.leagueoflegends.com/cdn/{version}/data/en_US/champion.json");
            using JsonDocument doc = JsonDocument.Parse(champData);
            JsonElement root = doc.RootElement;
            JsonElement data = root.GetProperty("data");

            var idToName = new Dictionary<int, string>();

            // Step 3: Iterate through each champion object in "data"
            foreach (JsonProperty champProp in data.EnumerateObject())
            {
                JsonElement champInfo = champProp.Value;

                // "key" is the champion id as string, "name" is champion name
                if (champInfo.TryGetProperty("key", out JsonElement keyElem) &&
                    champInfo.TryGetProperty("name", out JsonElement nameElem))
                {
                    if (int.TryParse(keyElem.GetString(), out int champId))
                    {
                        string champName = nameElem.GetString() ?? "Unknown";
                        idToName[champId] = champName;
                    }
                }
            }

            return idToName;
        }


        public static (List<Player> myTeam, List<Player> theirTeam) GetPlayersInfo(Dictionary<int, string> idToName, JObject response)
            {
                var myTeam = new List<Player>();
                var theirTeam = new List<Player>();

                foreach (var player in response["myTeam"])
                {
                    int championId = (int)player["championId"];
                    if (championId == 0) continue;

                    Player p = new Player(
                        team: "MyTeam",
                        role: (string)player["assignedPosition"],
                        gameName: (string)player["gameName"],
                        tagLine: (string)player["tagLine"],
                        puuid: (string)player["puuid"],
                        summonerId: (string)player["summonerId"],
                        championId: championId.ToString(),
                        spellD: player["spell1Id"]?.ToString() ?? "",
                        spellF: player["spell2Id"]?.ToString() ?? "",
                        idToName: idToName
                    );
                    myTeam.Add(p);
                }

                foreach (var player in response["theirTeam"])
                {
                    int championId = (int)player["championId"];
                    if (championId == 0) continue;

                    Player p = new Player(
                       team: "TheirTeam",
                        role: (string)player["assignedPosition"],
                        gameName: (string)player["gameName"],
                        tagLine: (string)player["tagLine"],
                        puuid: (string)player["puuid"],
                        summonerId: (string)player["summonerId"],
                        championId: championId.ToString(),
                        spellD: player["spell1Id"]?.ToString() ?? "",
                        spellF: player["spell2Id"]?.ToString() ?? "",
                        idToName: idToName
                    );
                    theirTeam.Add(p);
                }

                return (myTeam, theirTeam);
            }

        public async Task<Image> getChampImage(string championId)
        {
            string baseUrl = "https://raw.communitydragon.org/latest/plugins/rcp-be-lol-game-data/global/default/v1/champion-icons";
        
            Image champImage = await LoadImageFromUrlAsync($"{baseUrl}/{championId}.png");
            return champImage;
        }

        public static  Dictionary<string, int> getNameToId(Dictionary<int,string> idToName)
        {
            Dictionary<string, int> nameToId = idToName.ToDictionary(pair => pair.Value, pair => pair.Key);
            return nameToId;
        }


        private async Task PollChampSelect(string port, string password, Dictionary<int, string> idToName, Dictionary<string, int> nameToId)
        {
          
            try
            {
                var session = await GetChampSelectSessionAsync(port, password);
                var actions = session["actions"];
                if (actions == null) return;

                foreach (var actionGroup in actions)
                {
                    foreach (var action in actionGroup)
                    {
                        if ((string)action["type"] != "pick" /*|| !(bool)action["completed"]*/) continue;

                        int cellId = (int)action["actorCellId"];
                        int champId = (int)action["championId"];

                        if (!lastLockedInChampions.TryGetValue(cellId, out int lastChamp) || lastChamp != champId)
                        {
                            lastLockedInChampions[cellId] = champId;

                            // Find the team/position
                            var myTeam = session["myTeam"];
                            var theirTeam = session["theirTeam"];

                            bool isMyTeam = myTeam.Any(p => (int)p["cellId"] == cellId);
                            int index = -1;
                            JToken playerToken = null;

                            if (isMyTeam)
                            {
                                index = myTeam.ToList().FindIndex(p => (int)p["cellId"] == cellId);
                                playerToken = myTeam[index];
                            }
                            else
                            {
                                index = theirTeam.ToList().FindIndex(p => (int)p["cellId"] == cellId);
                                playerToken = theirTeam[index];
                            }

                            // Create Player object for counter lookup
                            Player p = new Player(
                                team: isMyTeam ? "MyTeam" : "TheirTeam",
                                role: (string)playerToken["assignedPosition"],
                                gameName: (string)playerToken["gameName"],
                                tagLine: (string)playerToken["tagLine"],
                                puuid: (string)playerToken["puuid"],
                                summonerId: (string)playerToken["summonerId"],
                                championId: champId.ToString(),
                                spellD: playerToken["spell1Id"]?.ToString() ?? "",
                                spellF: playerToken["spell2Id"]?.ToString() ?? "",
                                idToName: idToName
                            );

                            // Get images
                            Image champImage = await getChampImage(p.getChampionId());
                            List<Image> counterImages = new();
                            List<string> counters = p.getCounters();

                            foreach (var counter in p.getCounters())
                            {
                                if (nameToId.TryGetValue(counter, out int counterId))
                                {
                                    counterImages.Add(await getChampImage(counterId.ToString()));
                                }
                            }

                            UpdateChampionImage(index, isMyTeam, champImage, counterImages);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error polling champ select: {ex.Message}");
            }
        }


        //protected override async void OnLoad(EventArgs e)
        //{
        //    base.OnLoad(e);
        //    var (password, port) = GetLockfileInfo();
        //    var response = await GetChampSelectSessionAsync(port, password);
        //    var idToName = await getIdToName();
        //    var (myTeam, theirTeam) = GetPlayersInfo(idToName, response);
        //    Dictionary<string, int> nameToId = getNameToId(idToName);








        //    List<Image> myTeamImages = new List<Image>();
        //    int index = 0;

        //    foreach (Player p in myTeam)
        //    {
        //        List<Image> counterImages = new List<Image>();
        //        string championId = p.getChampionId();
        //        foreach(string counter in p. getCounters() )
        //        {
        //            if (nameToId.TryGetValue(counter, out int id))
        //            {
        //                counterImages.Add(await getChampImage("" + id));
        //            }
        //        }
        //        UpdateChampionImage(index, true,await getChampImage(championId),counterImages);
        //        index++;
        //    }
        //    index = 0;
        //    foreach (Player p in theirTeam)
        //    {
        //        List<Image> counterImages = new List<Image>();
        //        string championId = p.getChampionId();
        //        foreach (string counter in p.getCounters())
        //        {
        //            if (nameToId.TryGetValue(counter, out int id))
        //            {
        //                counterImages.Add(await getChampImage("" + id));
        //            }
        //        }
        //        UpdateChampionImage(index, false, await getChampImage(championId), counterImages);
        //        index++;
        //    }





        //    //// Load counter images
        //    //List<Image> counterImages = new();
        //    //    foreach (var counterName in counters)
        //    //    {
        //    //        if (champToId.TryGetValue(counterName, out int counterId))
        //    //        {
        //    //            string url = $"{baseUrl}/{counterId}.png";
        //    //            counterImages.Add(await LoadImageFromUrlAsync(url));
        //    //        }
        //    //    }

        //    //    // Update UI (index 0 = first slot, isMyTeam = true = left side)
        //    //    UpdateChampionImage(index: 0, isMyTeam: true, champImage, counterImages);
        //    //}
        //}

        private System.Windows.Forms.Timer updateTimer;

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            
            for (int i = 0; i < 10; i++)
            {
                if (i < 5)
                {
                    
                    UpdateChampionImage(i, true, noIcon, new List<Image>());
                }
                else
                {
                    UpdateChampionImage(i-5, false, noIcon, new List<Image>());
                }
            }

            var (password, port) = GetLockfileInfo();
            var idToName = await getIdToName();
            Dictionary<string, int> nameToId = getNameToId(idToName);

            updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = 1000; // 1 second
            updateTimer.Tick += async (s, evt) => await PollChampSelect(port, password, idToName, nameToId);
            updateTimer.Start();
        }


    }
}
