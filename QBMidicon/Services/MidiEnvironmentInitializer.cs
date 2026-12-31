using libMidi.SMF;

namespace QBMidicon.Services;

// libMidiの読み込み専用アセット（Config/Instrument/{GM,GS,XG}.json）と
// ユーザー書込み対象（%APPDATA%/QBMidicon/Config/Config.json）を分離初期化する。
public static class MidiEnvironmentInitializer
{
    public static void Initialize(string userDataDirectory)
    {
        if (string.IsNullOrWhiteSpace(userDataDirectory))
        {
            throw new ArgumentException("User data directory must not be empty.", nameof(userDataDirectory));
        }

        // InstMap.Map は初回アクセス時に現在の ConverterSetting.Root 配下の Config/Instrument を読み込んでキャッシュする。
        // そのため、Root をアプリ配置先（BaseDirectory）にした状態で先に InstMap.Map を初期化し、
        // その後に ConverterSetting.Root をユーザーデータ領域へ切り替えることで Config/Config.json と分離する。
        ConverterSetting.Root = AppDomain.CurrentDomain.BaseDirectory;
        _ = InstMap.Map;

        Directory.CreateDirectory(userDataDirectory);
        ConverterSetting.Root = userDataDirectory;
    }

    public static void SaveConfig()
    {
        SMFConverter.SaveConfig();
    }
}
