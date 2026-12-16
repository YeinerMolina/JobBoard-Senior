using AutoMapper;
using JobBoard.Mapping.Profiles;
using JobBoard.Web.Profiles;

namespace JobBoard.Tests.Support
{
    internal static class AppMapper
    {
        public static readonly MapperConfiguration Configuration = new MapperConfiguration(cfg =>
            cfg.AddMaps(typeof(JobOfferProfile).Assembly, typeof(JobOfferViewModelProfile).Assembly));

        public static IMapper Create() => Configuration.CreateMapper();
    }
}
