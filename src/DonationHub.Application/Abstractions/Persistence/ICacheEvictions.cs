namespace DonationHub.Application.Abstractions.Persistence;

public interface ICacheEvictions
{
    void Key(string key);

    void Group(string group);

    Task RunAsync();
}
