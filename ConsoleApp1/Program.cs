using System;
using System.Collections.Generic;
using System.Threading;

namespace SpaceShooter
{
    class Program
    {
        // --- Temel yapı ---
        static bool gameOver = false;
        static int score = 0;
        static int delay = 100;

        // --- Oyuncu gemisi ---
        static int playerX = 40;
        static int playerY = 20;
        static string[] playerShape =
        {
            "   <<▲>>   ",
            "    ███    ",
            "   █████   ",
            "  ██ ║ ██  "
        };

        // --- Düşmanlar ---
        static List<(int x, int y)> enemies = new List<(int, int)>();
        static string enemyChar = "<<▼>>";


        static Random rnd = new Random();

        // --- Mermiler ---
        static List<(int x, int y)> bullets = new List<(int, int)>();
        static string bulletChar = "│";

        // --- Altınlar ---
        static List<(int x, int y)> coins = new List<(int, int)>();
        static string coinChar = "***"; // yıldız altın

        static void Main()
        {
            Console.CursorVisible = false;
            Console.Title = "Space Shooter ✨";

            // Oyuncuyu pencere boyutuna göre ortala (eğer konsol çok küçükse sınırları uygula)
            EnsurePlayerInBounds();

            while (!gameOver)
            {
                HandleInput();
                UpdateGame();
                DrawScreen();
                Thread.Sleep(delay);
            }

            Console.Clear();
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth / 2) - 6), Math.Max(0, (Console.WindowHeight / 2) - 2));
            Console.WriteLine("<<* GAME OVER *>>");
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth / 2) - 8), Math.Max(0, (Console.WindowHeight / 2)));
            Console.WriteLine($"Final Score: {score}");
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth / 2) - 12), Math.Max(0, (Console.WindowHeight / 2) + 2));
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }

        static void EnsurePlayerInBounds()
        {
            int shipWidth = playerShape[0].Length;
            if (Console.WindowWidth < shipWidth + 4)
            {
                // Konsol çok darsa minimal ayar
                playerX = 2;
            }
            else
            {
                // Başlangıçta ortala
                playerX = (Console.WindowWidth - shipWidth) / 2;
            }

            // PlayerY konsol yüksekliğine uygun hale getir
            if (Console.WindowHeight < playerY + playerShape.Length + 2)
                playerY = Math.Max(2, Console.WindowHeight - playerShape.Length - 2);
        }

        static void HandleInput()
        {
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true).Key;
                int shipWidth = playerShape[0].Length;

                if (key == ConsoleKey.LeftArrow && playerX > 1)
                    playerX--;
                else if (key == ConsoleKey.RightArrow && playerX < Console.WindowWidth - shipWidth - 1)
                    playerX++;
                else if (key == ConsoleKey.Spacebar)
                {
                    // Mermi geminin ortasından çıksın (orta sütun)
                    int bulletX = playerX + shipWidth / 2;
                    int bulletY = playerY - 1;
                    bullets.Add((bulletX, bulletY));
                }
            }
        }

        static void UpdateGame()
        {
            int enemyWidth = enemyChar.Length;

            // Yeni düşman oluştur (sağdan taşma olmaması için sınır hesapla)
            if (rnd.Next(0, 8) == 0)
            {
                int maxX = Math.Max(1, Console.WindowWidth - enemyWidth - 1);
                enemies.Add((rnd.Next(1, maxX), 0));
            }

            // Yeni altın oluştur
            if (rnd.Next(0, 20) == 0)
            {
                int maxXc = Math.Max(1, Console.WindowWidth - 2);
                coins.Add((rnd.Next(1, maxXc), 0));
            }

            // Mermileri yukarı hareket ettir
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                bullets[i] = (bullets[i].x, bullets[i].y - 1);
                if (bullets[i].y < 0)
                    bullets.RemoveAt(i);
            }

            // Düşmanları aşağı hareket ettir
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                enemies[i] = (enemies[i].x, enemies[i].y + 1);
            }

            // Altınları aşağı hareket ettir
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                coins[i] = (coins[i].x, coins[i].y + 1);
                if (coins[i].y >= Console.WindowHeight - 1)
                    coins.RemoveAt(i);
            }

            // --- GÜÇLENDİRİLMİŞ: Mermi - Düşman çarpışması ---
            // Ters döngü ile güvenli kaldırma
            for (int bi = bullets.Count - 1; bi >= 0; bi--)
            {
                var bullet = bullets[bi];
                bool bulletRemoved = false;

                for (int ei = enemies.Count - 1; ei >= 0; ei--)
                {
                    var enemy = enemies[ei];
                    int enemyStart = enemy.x;
                    int enemyEnd = enemy.x + enemyWidth - 1; // inclusive son sütun

                    if (bullet.y == enemy.y && bullet.x >= enemyStart && bullet.x <= enemyEnd)
                    {
                        // Çarpışma: mermi ve düşmanı kaldır, skor ver
                        bullets.RemoveAt(bi);
                        enemies.RemoveAt(ei);
                        score += 10;
                        bulletRemoved = true;

                        // Patlama efekti (kısa)
                        if (enemy.y >= 0 && enemy.y < Console.WindowHeight && enemyStart >= 0 && enemyStart < Console.WindowWidth)
                        {
                            Console.SetCursorPosition(Math.Min(Console.WindowWidth - 1, enemyStart), Math.Min(Console.WindowHeight - 1, enemy.y));
                            Console.ForegroundColor = ConsoleColor.DarkRed;
                            Console.Write("💥");
                            Thread.Sleep(45);
                        }

                        break; // bu mermi zaten yok oldu
                    }
                }

                if (bulletRemoved)
                    continue;
            }

            // Düşmanlar ekranın altına inerse (geçerse +5)
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e.y >= Console.WindowHeight - 1)
                {
                    enemies.RemoveAt(i);
                    score += 5;
                    continue;
                }

                // Oyuncuya çarpışma kontrolü (gemi çok satırlı olduğu için her satırı kontrol et)
                for (int r = 0; r < playerShape.Length; r++)
                {
                    int playerRowY = playerY + r;
                    int playerStartX = playerX;
                    int playerEndX = playerX + playerShape[r].Length - 1;

                    if (e.y == playerRowY && e.x >= playerStartX && e.x <= playerEndX)
                    {
                        gameOver = true;
                        break;
                    }
                }

                if (gameOver) break;
            }

            // Altın toplama (gemi herhangi bir kısmına değince)
            for (int ci = coins.Count - 1; ci >= 0; ci--)
            {
                var coin = coins[ci];
                bool collected = false;
                for (int r = 0; r < playerShape.Length; r++)
                {
                    int playerRowY = playerY + r;
                    int playerStartX = playerX;
                    int playerEndX = playerX + playerShape[r].Length - 1;

                    if (coin.y == playerRowY && coin.x >= playerStartX && coin.x <= playerEndX)
                    {
                        coins.RemoveAt(ci);
                        score += 3;
                        collected = true;
                        break;
                    }
                }
                if (collected) continue;
            }

            // Konsol yeniden boyutlandırıldıysa oyuncuyu sınır içine al
            ClampPlayerToWindow();
        }

        static void ClampPlayerToWindow()
        {
            int shipWidth = playerShape[0].Length;
            if (playerX < 1) playerX = 1;
            if (playerX > Console.WindowWidth - shipWidth - 1) playerX = Math.Max(1, Console.WindowWidth - shipWidth - 1);
            if (playerY < 1) playerY = 1;
            if (playerY > Console.WindowHeight - playerShape.Length - 1) playerY = Math.Max(1, Console.WindowHeight - playerShape.Length - 1);
        }

        static void DrawScreen()
        {
            Console.Clear();

            // Oyuncu gemisini çiz
            Console.ForegroundColor = ConsoleColor.Cyan;
            for (int i = 0; i < playerShape.Length; i++)
            {
                int drawY = playerY + i;
                if (drawY < 0 || drawY >= Console.WindowHeight) continue;
                int drawX = Math.Min(Math.Max(0, playerX), Math.Max(0, Console.WindowWidth - playerShape[i].Length));
                Console.SetCursorPosition(drawX, drawY);
                Console.Write(playerShape[i]);
            }

            // Düşmanlar
            Console.ForegroundColor = ConsoleColor.Red;
            foreach (var e in enemies.ToArray())
            {
                if (e.y >= 0 && e.y < Console.WindowHeight)
                {
                    int drawX = Math.Min(Math.Max(0, e.x), Math.Max(0, Console.WindowWidth - enemyChar.Length));
                    Console.SetCursorPosition(drawX, e.y);
                    Console.Write(enemyChar);
                }
            }

            // Mermiler
            Console.ForegroundColor = ConsoleColor.Yellow;
            foreach (var b in bullets.ToArray())
            {
                if (b.y >= 0 && b.y < Console.WindowHeight && b.x >= 0 && b.x < Console.WindowWidth)
                {
                    Console.SetCursorPosition(Math.Min(b.x, Console.WindowWidth - 1), b.y);
                    Console.Write(bulletChar);
                }
            }

            // Altınlar
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            foreach (var c in coins.ToArray())
            {
                if (c.y >= 0 && c.y < Console.WindowHeight && c.x >= 0 && c.x < Console.WindowWidth)
                {
                    Console.SetCursorPosition(c.x, c.y);
                    Console.Write(coinChar);
                }
            }

            // Skor
            Console.ForegroundColor = ConsoleColor.White;
            Console.SetCursorPosition(0, 0);
            Console.Write($"Score: {score}");
        }
    }
}
