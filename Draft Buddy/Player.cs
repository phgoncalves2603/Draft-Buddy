using HtmlAgilityPack;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using HtmlDocument = HtmlAgilityPack.HtmlDocument;


namespace Draft_Buddy
{
    public class Player
    {
        private string team;
        private string gameName;
        private string tagLine;
        private string puuid;
        private string summonerId;
        private string champion;
        private string championId;
        private List <string> role;
        private string spellD;
        private string spellF;
        private List<string> counter;


        public Player(string team)
        {
            this.team = team;
            championId = "-1";
        }

        public Player(string team, string role, string gameName, string tagLine, string puuid, string summonerId, string championId, string spellD, string spellF, Dictionary<int, string> idToName)
        {
            this.team = team;
            this.gameName = !string.IsNullOrEmpty(gameName) ? gameName : "Unknown";
            this.tagLine = !string.IsNullOrEmpty(tagLine) ? tagLine:"Unknown";
            this.puuid = !string.IsNullOrEmpty(puuid) ? puuid : "Unknown";
            this.summonerId = !string.IsNullOrEmpty(summonerId) ? summonerId : "Unknown";
            champion = idToName.TryGetValue(int.Parse(championId), out string name)? name: "-1";
        
            this.championId = championId != "0" ? championId : "-1";
            //this.role = !string.IsNullOrEmpty(role) ? new List<string> { role } : getRoles(champion);
            this.spellD = spellD != "" ? spellD : "";
            this.spellF = spellF != "" ? spellF : "";
            this.counter = champion!="Unknow"?getCounters(champion):new List<string> {"Unknow"};

        }

        private List<string> getRoles(string champion)
        {
            List<string> roles = new List<string>();
            try
            {
                string url = $"https://www.leagueofgraphs.com/champions/stats/{champion.ToLower()}";
                HtmlWeb web = new HtmlWeb();
                HtmlAgilityPack.HtmlDocument doc = web.Load(url);
                var tables = doc.DocumentNode.SelectNodes("//table[contains(@class, 'data_table')]");
                HtmlNode roleTable = tables?.FirstOrDefault(t => t.InnerText.Contains("Role") && t.InnerText.Contains("Winrate"));

                if (roleTable != null)
                {
                    var rows = roleTable.SelectNodes(".//tr").Skip(1);
                    foreach (var row in rows)
                    {
                        var roleCell = row.SelectSingleNode(".//td/a");
                        if (roleCell != null)
                        {
                            roles.Add(roleCell.InnerText.Trim());
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error fetching roles {champion}: ${e.Message}");

            }
            return roles;
        }

        private List<string> getCounters(string champion)
        {
            List<string> counters = new List<string>();
            try
            {
                string url = $"https://www.leagueofgraphs.com/champions/counters/{champion.ToLower().Replace(" ","").Replace("'","").Replace(".","")}";
                HtmlWeb web = new HtmlWeb();
                HtmlAgilityPack.HtmlDocument doc = web.Load(url);

                var h3 = doc.DocumentNode.SelectSingleNode($"//h3[@class='box-title medium-title' and contains(text(), '{champion} loses lane against')]");
                var table = h3?.SelectSingleNode("following-sibling::table");

                if (table != null)
                {
                    var rows = table.SelectNodes(".//tr").Skip(1).Take(5);
                    foreach (var row in rows)
                    {
                        var counterName = row.SelectSingleNode(".//span[@class='name']");
                        if (counterName != null)
                        {
                            counters.Add(counterName.InnerText.Trim());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching counters for {champion}: {ex.Message}");
            }
            return counters;
        }

        public override string ToString()
        {
            string roleStr = role != null ? string.Join(", ", role) : "Unknown Role";
            string counterStr = counter != null ? string.Join(", ", counter) : "None";
            return team == "theirTeam"
                ? $"{champion}~[{roleStr}]: counters: [{counterStr}]"
                : $"[{roleStr}]: {champion}: counters: [{counterStr}]";
        }
        public string getChampionName()
        {
            return champion;
        }
        public string getChampionId()
        {
            return championId;
        }
        public List<string> getCounters()
        {
            counter = getCounters(champion); //update the counters
            return counter;
        }
        public void setChampion(string champion)
        {
            this.champion = champion;
        }
    }
}
