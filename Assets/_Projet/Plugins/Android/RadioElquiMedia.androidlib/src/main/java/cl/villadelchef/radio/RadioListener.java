package cl.villadelchef.radio;

import android.app.Activity;
import android.app.NotificationManager;
import android.content.ComponentName;
import android.content.Intent;
import android.media.MediaMetadata;
import android.media.session.MediaController;
import android.media.session.MediaSessionManager;
import android.media.session.PlaybackState;
import android.os.Build;
import android.provider.Settings;
import android.service.notification.NotificationListenerService;
import org.json.JSONException;
import org.json.JSONObject;

// No notification callbacks. Android uses this component to authorize session access.
public final class RadioListener extends NotificationListenerService {
    public static boolean hasAccess(Activity activity) {
        try {
            ComponentName component = new ComponentName(activity, RadioListener.class);
            if (Build.VERSION.SDK_INT >= 27) {
                return activity.getSystemService(NotificationManager.class)
                        .isNotificationListenerAccessGranted(component);
            }
            String enabled = Settings.Secure.getString(activity.getContentResolver(),
                    "enabled_notification_listeners");
            if (enabled != null) {
                for (String entry : enabled.split(":")) {
                    if (component.equals(ComponentName.unflattenFromString(entry))) return true;
                }
            }
        } catch (RuntimeException ignored) { }
        return false;
    }

    public static String read(Activity activity) {
        if (!hasAccess(activity)) return null;
        try {
            MediaSessionManager manager = activity.getSystemService(MediaSessionManager.class);
            ComponentName component = new ComponentName(activity, RadioListener.class);
            for (MediaController session : manager.getActiveSessions(component)) {
                try {
                    PlaybackState state = session.getPlaybackState();
                    if (state == null || state.getState() != PlaybackState.STATE_PLAYING) continue;
                    MediaMetadata data = session.getMetadata();
                    if (data == null) continue;
                    String title = data.getString(MediaMetadata.METADATA_KEY_TITLE);
                    String artist = data.getString(MediaMetadata.METADATA_KEY_ARTIST);
                    if (title == null || title.trim().isEmpty() || title.length() > 512 ||
                            (artist != null && artist.length() > 512)) continue;
                    return new JSONObject().put("playing", true).put("title", title)
                            .put("artist", artist == null ? "" : artist).toString();
                } catch (RuntimeException | JSONException ignored) { }
            }
        } catch (RuntimeException ignored) { }
        return "{\"playing\":false}";
    }

    public static void openSettings(Activity activity) {
        activity.runOnUiThread(() -> {
            try {
                activity.startActivity(new Intent(Settings.ACTION_NOTIFICATION_LISTENER_SETTINGS));
            } catch (RuntimeException ignored) { }
        });
    }
}
