// Keeps the game audible with the iPhone ring/silent switch flipped (Ahmed's standing rule: sound plays through
// the switch, music included). Unity starts the audio session as AVAudioSessionCategorySoloAmbient, which the
// switch silences, so the category is set to Playback instead.
//
// MixWithOthers is deliberately not used: the game should not talk over whatever he is already listening to.
// The category is applied at load and again on every activation, because Unity re-creates its audio session
// when it initialises audio and when the app returns from the background.
#import <AVFoundation/AVFoundation.h>
#import <UIKit/UIKit.h>

static void MaedaApplyAudioSession(void)
{
    AVAudioSession *session = [AVAudioSession sharedInstance];
    NSError *error = nil;
    if (![session setCategory:AVAudioSessionCategoryPlayback error:&error])
    {
        NSLog(@"[Maeda] audio session category failed: %@", error);
        return;
    }
    if (![session setActive:YES error:&error])
        NSLog(@"[Maeda] audio session activation failed: %@", error);
}

// Google's full-screen ads put the session in a category that the switch silences, and do not put it back. The game asks
// for its own again after every ad (Sound.Hush).
extern "C" void MaedaAudioSessionRestore(void)
{
    MaedaApplyAudioSession();
}

__attribute__((constructor))
static void MaedaAudioSessionInstall(void)
{
    MaedaApplyAudioSession();
    [[NSNotificationCenter defaultCenter] addObserverForName:UIApplicationDidBecomeActiveNotification
                                                      object:nil
                                                       queue:[NSOperationQueue mainQueue]
                                                  usingBlock:^(NSNotification *note) {
        MaedaApplyAudioSession();
    }];
}
