using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using static Telegram.Bot.TelegramBotClient;
using DotNetEnv;
using System.Text.Json;
using System.Diagnostics.Tracing;

class Bot
{
    // клиент для работы с Telegram Bot API
    private static ITelegramBotClient botClient;

    // объект с настройками работы бота
    private static ReceiverOptions receiverOptions;

    private class Word
    {
        public string word {  get; set; }
        public string[] translation { get; set; }
        public string example { get; set; }
        public Word(string word, string[] translation, string example)
        {
            this.word = word;
            this.translation = translation;
            this.example = example;
        }
    }
    private static List<Word> words;

    //static ChatId PollChatID = null;
    //static int PollMessageID = 0;
    //static bool PollStarted = false;

    public static string quizQuestion = "Какое слово переводистся как: ?";
    public static readonly InputPollOption[] quizAnswers = new InputPollOption[4];
    public const bool IsAnonymous = false;

    public const PollType botQuizType = PollType.Quiz;
    public const bool IsMultiple = false;
    public static readonly DateTime? CloseDate = null;

    public const int quizTime = 60; // 1m
    public int CorrectOptionId = 0; 
    public const string Explaination = "Unknown";

    public static Poll LastPollData = null;

    static async Task Main()
    {
        // берем массив слов с переводом и примером из json (может потом переделаю на бд)
        words = JsonSerializer.Deserialize<List<Word>>(File.ReadAllText("words.json"));

        // загружаю переменные из файла .env
        Env.Load();
        string boToken = Environment.GetEnvironmentVariable("BOT_TOKEN");
        botClient = new TelegramBotClient(boToken); 
        receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = new[] // типы получаемых Update`ов
            {
                // Сообщения (текст, фото/видео, голосовые/видео сообщения и т.д.)
                UpdateType.Message, 
                // обработчик нажатия inline-кнопок
                UpdateType.CallbackQuery,
            },
            // False - обработать прешедшие (пока бот был оффлайн) сообщения
            DropPendingUpdates = false,
        };

        using var cts = new CancellationTokenSource();

        // UpdateHander - обработчик приходящих Update`ов
        // ErrorHandler - обработчик ошибок, связанных с Bot API
        botClient.StartReceiving(UpdateHandler, ErrorHandler, receiverOptions, cts.Token); // Запускаем бота

        var me = await botClient.GetMe(); // Создаем переменную, в которую помещаем информацию о нашем боте.
        Console.WriteLine($"{me.FirstName} запущен!");

        await Task.Delay(-1); // Устанавливаем бесконечную задержку, чтобы наш бот работал постоянно
    }

    private static async Task UpdateHandler(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {


        Random random = new Random();
        var replyKeyboard = new ReplyKeyboardMarkup(
            new List<KeyboardButton[]>()
            {
                //new KeyboardButton[]
                //{
                //    new KeyboardButton("Мой прогресс"),
                //},
                new KeyboardButton[]
                {
                    new KeyboardButton("Новое слово"),
                    new KeyboardButton("Викторина"),
                },
            })
        {  // автоматическое изменение размера клавиатуры, если не стоит true,
           // тогда клавиатура растягивается 
            ResizeKeyboard = true
        };

        // Тут создаем нашу клавиатуру
        var inlineKeyboard = new InlineKeyboardMarkup(
            new List<InlineKeyboardButton[]>()
            {
                new InlineKeyboardButton[] // тут создаем массив кнопок
                {
                    InlineKeyboardButton.WithCallbackData("Нет, случайно нажал(а)!", "dntStart"),
                    InlineKeyboardButton.WithCallbackData("Да, уверен(а)!", "start"),
                },
            }
        );

        // Обязательно ставим блок try-catch, чтобы наш бот не "падал" в случае каких-либо ошибок
        try
        {
            // Сразу же ставим конструкцию switch, чтобы обрабатывать приходящие Update
            switch (update.Type)
            {
                case UpdateType.Message:
                {
                    // эта переменная будет содержать в себе все связанное с сообщениями
                    var message = update.Message;
                    var user = message.From;

                    // Выводим на экран то, что пишут нашему боту, а также небольшую информацию об отправителе
                    Console.WriteLine($"{user.FirstName} ({user.Id}) написал сообщение: {message.Text}");

                    // Chat - содержит всю информацию о чате
                    var chat = message.Chat;
                    // Добавляем проверку на тип Message
                    switch (message.Type)
                    {
                        // текстовый тип сообщения
                        case MessageType.Text:
                        {
                            // обрабатываем команду /start
                            if (message.Text == "/start")
                            {
                                await botClient.SendMessage(
                                    chat.Id,
                                    "Добро пожаловать! Бот для изучения английского языка \"Woody English\" постарается тебе помочь с освоением! Выбери с чего начать:",
                                    replyMarkup: replyKeyboard
                                ); // передаем клавиатуру в параметр replyMarkup

                                return;
                            }

                            if (message.Text.ToLower() == "начать заново")
                            {
                                await botClient.SendMessage(
                                    chat.Id,
                                    "Ты уверен(а), что хочешь начать заново?",
                                    replyMarkup: inlineKeyboard
                                ); // Все клавиатуры передаются в параметр replyMarkup
                                return;
                            }

                            if (message.Text.ToLower() == "мой прогресс")
                            {
                                await botClient.SendMessage(
                                    chat.Id,
                                    "Твой прогресс:"
                                );
                                return;
                            }

                            if (message.Text.ToLower() == "новое слово")
                            {
                                int index = random.Next(0, words.Count);
                                string translation = words[index].translation[0];
                                for (int i = 1; i < words[index].translation.Length; i++)
                                {
                                    translation += ", " + words[index].translation[i];
                                }
                                await botClient.SendMessage(
                                    chat.Id,
                                    $"🔍 <b>Слово</b>: {words[index].word}\n\n🤩 <b>Перевод</b>:\n<i>{translation}</i>" +
                                    $"\n\n👇 <b>Пример использования</b>:\n<blockquote>{words[index].example}</blockquote>",
                                    parseMode: ParseMode.Html
                                );
                                return;
                            }
                            if (message.Text.ToLower() == "викторина")
                            {
                                int index = random.Next(0, words.Count);
                                int answerIndex = random.Next(0, 4);
                                quizAnswers[answerIndex] = words[index].word;

                                string translation = words[index].translation[0];
                                for (int i = 1; i < words[index].translation.Length; i++)
                                {
                                    translation += ", " + words[index].translation[i];
                                }
                                quizQuestion = $"🧠 Какое из слов переводится как:\n{translation}?";
                                for (int i = 0; i < answerIndex; i++)
                                {
                                    int optIndex = random.Next(0, 26);
                                    while (optIndex == index)
                                    {
                                        optIndex = random.Next(0, 26);
                                    }
                                    quizAnswers[i] = words[optIndex].word;
                                }
                                for (int i = answerIndex+1; i < 4; i++)
                                {
                                    int optIndex = random.Next(0, 26);
                                    while (optIndex == index)
                                    {
                                        optIndex = random.Next(0, 26);
                                    }
                                    quizAnswers[i] = words[optIndex].word;
                                }
                                //await botClient.SendMessage(
                                //    chat.Id,
                                //    "Отлично!\nВыбери правильный вариант ответа:"
                                //);

                                await botClient.SendPoll(
                                    chat.Id, 
                                    quizQuestion, 
                                    quizAnswers, 
                                    IsAnonymous, 
                                    PollType.Quiz, 
                                    false, 
                                    new int[] { answerIndex });

                                return;
                            }
                            return;
                        }

                    default:
                        {
                            await botClient.SendMessage(
                                chat.Id,
                                "Используй только текст!");
                            return;
                        }
                    }
                }
                case UpdateType.CallbackQuery:
                {
                    var callBack = update.CallbackQuery;
                    var button = callBack.Data;
                    var chat = callBack.Message.Chat;
                    var user = callBack.Message.From;
                    Console.WriteLine($"Inline query received: {button}");
                    //var button = inlineQuery.Query;
                    if (button == "dntStart")
                    {
                        await botClient.AnswerCallbackQuery(callBack.Id);
                        await botClient.EditMessageReplyMarkup(
                            chat.Id,
                            callBack.Message.Id,
                            replyMarkup: null
                        );
                        await botClient.SendMessage(chat.Id, "Ура, продолжим дальше!");
                        return;
                    }
                    if (button == "start")
                    {
                        await botClient.AnswerCallbackQuery(callBack.Id);
                        await botClient.EditMessageReplyMarkup(
                            chat.Id,
                            callBack.Message.Id,
                            replyMarkup: null
                        );
                        await botClient.SendMessage(chat.Id, "Хорошо, начнем заново!");
                
                        return;
                    }
                    
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
        }
    }

    private static Task ErrorHandler(ITelegramBotClient botClient, Exception error, CancellationToken cancellationToken)
    {
        // Тут создадим переменную, в которую поместим код ошибки и её сообщение 
        var ErrorMessage = error switch
        {
            ApiRequestException apiRequestException
                => $"Telegram API Error:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}",
            _ => error.ToString()
        };

        Console.WriteLine(ErrorMessage);
        return Task.CompletedTask;
    }
}