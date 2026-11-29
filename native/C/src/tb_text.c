#include "tb_text.h"

static int is_ascii_space(char value)
{
    return value == ' ' || value == '\t' || value == '\n' ||
           value == '\r' || value == '\v' || value == '\f';
}

int tb_trim_ascii(const char *source, char *destination, size_t capacity)
{
    const char *begin;
    const char *end;
    size_t length;
    size_t index;

    if (source == NULL || destination == NULL || capacity == 0) {
        return -1;
    }

    begin = source;
    while (*begin != '\0' && is_ascii_space(*begin)) {
        ++begin;
    }

    end = begin;
    while (*end != '\0') {
        ++end;
    }
    while (end > begin && is_ascii_space(*(end - 1))) {
        --end;
    }

    length = (size_t)(end - begin);
    if (length >= capacity) {
        return -2;
    }

    for (index = 0; index < length; ++index) {
        destination[index] = begin[index];
    }
    destination[length] = '\0';
    return 0;
}
