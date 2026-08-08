using EmoticonBinder.Core.Models;

namespace EmoticonBinder.Core.Storage;

public interface IEmoticonRepository
{
    IReadOnlyList<Emoticon> GetAll();
    Emoticon? GetById(Guid id);
    void Add(Emoticon emoticon);
    void Update(Emoticon emoticon);
    void Delete(Guid id);
}
