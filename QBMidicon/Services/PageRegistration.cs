using libQBAvalonia.Attributes;

namespace QBMidicon.Services;

public sealed record PageRegistration(Type ViewModelType, Type ViewType, PageCacheMode CacheMode);
