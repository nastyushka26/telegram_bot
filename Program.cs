using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using static Telegram.Bot.TelegramBotClient;
using DotNetEnv;

class Bot
{
    // Это клиент для работы с Telegram Bot API, который позволяет отправлять сообщения, управлять ботом, подписываться на обновления и многое другое.
    private static ITelegramBotClient _botClient;

    // Это объект с настройками работы бота. Здесь мы будем указывать, какие типы Update мы будем получать, Timeout бота и так далее.
    private static ReceiverOptions _receiverOptions;

    static async Task Main()
    {
        // Загружаем переменные из файла .env
        Env.Load();
        string boToken = Environment.GetEnvironmentVariable("BOT_TOKEN");
        _botClient = new TelegramBotClient(boToken); // Присваиваем нашей переменной значение, в параметре передаем Token, полученный от BotFather
        _receiverOptions = new ReceiverOptions // Также присваем значение настройкам бота
        {
            AllowedUpdates = new[] // Тут указываем типы получаемых Update`ов, о них подробнее расказано тут https://core.telegram.org/bots/api#update
            {
                UpdateType.Message, // Сообщения (текст, фото/видео, голосовые/видео сообщения и т.д.)
            },
            // Параметр, отвечающий за обработку сообщений, пришедших за то время, когда ваш бот был оффлайн
            // True - не обрабатывать, False (стоит по умолчанию) - обрабаывать
            DropPendingUpdates = true,
        };

        using var cts = new CancellationTokenSource();

        // UpdateHander - обработчик приходящих Update`ов
        // ErrorHandler - обработчик ошибок, связанных с Bot API
        _botClient.StartReceiving(UpdateHandler, ErrorHandler, _receiverOptions, cts.Token); // Запускаем бота

        var me = await _botClient.GetMe(); // Создаем переменную, в которую помещаем информацию о нашем боте.
        Console.WriteLine($"{me.FirstName} запущен!");

        await Task.Delay(-1); // Устанавливаем бесконечную задержку, чтобы наш бот работал постоянно
    }

    private static async Task UpdateHandler(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        var replyKeyboard = new ReplyKeyboardMarkup(
            new List<KeyboardButton[]>()
            {
                new KeyboardButton[]
                {
                    new KeyboardButton("Начать заново"),
                    new KeyboardButton("Мой прогресс"),
                },
                new KeyboardButton[]
                {
                    new KeyboardButton("Новые слова"),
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
                    InlineKeyboardButton.WithCallbackData("Ой, нет, случайно нажал(а)!", "button1"),
                    InlineKeyboardButton.WithCallbackData("Да, уверен(а)!", "button2"),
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

                            if (message.Text == "Начать заново")
                            {
                                await botClient.SendMessage(
                                    chat.Id,
                                    "Ты уверен, что хочешь начать заново?",
                                    replyMarkup: inlineKeyboard
                                ); // Все клавиатуры передаются в параметр replyMarkup
                                return;
                            }

                            if (message.Text == "Мой прогресс")
                            {
                                await botClient.SendMessage(
                                    chat.Id,
                                    "Твой прогресс:"
                                );
                                return;
                            }

                            if (message.Text == "Новые слова")
                            {
                                await botClient.SendMessage(
                                    chat.Id,
                                    "Слово: pineapple"
                                );
                                return;
                            }
                            if (message.Text == "Викторина")
                            {
                                await botClient.SendMessage(
                                    chat.Id,
                                    "Отлично!\nВыбери правильный вариант ответа:"
                                );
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