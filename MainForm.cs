using System;
using System.Collections.Generic;
using System.Drawing;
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

        public MainForm()
        {
            this.Text = "LoL Scout";
            this.ClientSize = new Size(1024, 576);
            this.BackColor = Color.Black;
            this.StartPosition = FormStartPosition.CenterScreen;

            InitializeChampionLayout();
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
            }
            else
            {
                enemyTeamChamps[index].Image = champImage;
                for (int i = 0; i < counterImages.Count && i < 5; i++)
                    enemyTeamCounters[index][i].Image = counterImages[i];
            }
        }

        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
