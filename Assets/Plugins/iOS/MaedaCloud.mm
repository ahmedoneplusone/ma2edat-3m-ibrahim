// iCloud key-value store for مائدة عم إبراهيم: one small JSON snapshot of the player's progress, synced by iOS with the
// phone's Apple ID. Works without any login screen. Called from CloudSave.cs.
#import <Foundation/Foundation.h>

static BOOL gMaedaChanged = NO;

extern "C" {

void _MaedaKVStart()
{
    static BOOL started = NO;
    if (started) return;
    started = YES;
    NSUbiquitousKeyValueStore *store = [NSUbiquitousKeyValueStore defaultStore];
    [[NSNotificationCenter defaultCenter] addObserverForName:NSUbiquitousKeyValueStoreDidChangeExternallyNotification
                                                      object:store queue:[NSOperationQueue mainQueue]
                                                  usingBlock:^(NSNotification *note) { gMaedaChanged = YES; }];
    [store synchronize];
}

void _MaedaKVSet(const char *key, const char *value)
{
    if (key == NULL || value == NULL) return;
    NSUbiquitousKeyValueStore *store = [NSUbiquitousKeyValueStore defaultStore];
    [store setString:[NSString stringWithUTF8String:value] forKey:[NSString stringWithUTF8String:key]];
    [store synchronize];
}

// The returned string is malloc'd; the C# marshaller frees it.
char *_MaedaKVGet(const char *key)
{
    if (key == NULL) return NULL;
    NSString *s = [[NSUbiquitousKeyValueStore defaultStore] stringForKey:[NSString stringWithUTF8String:key]];
    if (s == nil) return NULL;
    const char *u = [s UTF8String];
    char *out = (char *)malloc(strlen(u) + 1);
    strcpy(out, u);
    return out;
}

bool _MaedaKVChanged()
{
    BOOL c = gMaedaChanged;
    gMaedaChanged = NO;
    return c;
}

}
