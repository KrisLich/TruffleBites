namespace TruffleBites.Core.Abstractions;

public interface IMovieDetailsCache
{
    long GetSizeInBytes();
    void Clear();
}