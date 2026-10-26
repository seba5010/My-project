package com.villadelchef.radioelqui;

import android.app.Activity;
import android.app.Fragment;
import android.content.ContentResolver;
import android.content.Intent;
import android.database.Cursor;
import android.net.Uri;
import android.os.Bundle;
import android.provider.OpenableColumns;
import com.unity3d.player.UnityPlayer;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.security.MessageDigest;

public final class RadioElquiFilePicker {
    private static final String TAG = "RadioElquiFilePicker";

    public static void pickAudio(final String gameObject, final String callback) {
        final Activity activity = UnityPlayer.currentActivity;
        activity.runOnUiThread(() -> {
            PickerFragment fragment = (PickerFragment) activity.getFragmentManager().findFragmentByTag(TAG);
            if (fragment == null) {
                fragment = new PickerFragment();
                Bundle args = new Bundle();
                args.putString("gameObject", gameObject);
                args.putString("callback", callback);
                fragment.setArguments(args);
                activity.getFragmentManager().beginTransaction().add(fragment, TAG).commitAllowingStateLoss();
                activity.getFragmentManager().executePendingTransactions();
            }
            fragment.open();
        });
    }

    public static final class PickerFragment extends Fragment {
        private static final int REQUEST_AUDIO = 7351;

        void open() {
            Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
            intent.addCategory(Intent.CATEGORY_OPENABLE);
            intent.setType("audio/*");
            startActivityForResult(intent, REQUEST_AUDIO);
        }

        @Override public void onActivityResult(int requestCode, int resultCode, Intent data) {
            super.onActivityResult(requestCode, resultCode, data);
            if (requestCode != REQUEST_AUDIO) return;
            if (resultCode != Activity.RESULT_OK || data == null || data.getData() == null) {
                send("ERR|Seleccion cancelada.");
                return;
            }
            final Uri uri = data.getData();
            new Thread(() -> importUri(uri), "RadioElquiImport").start();
        }

        private void importUri(Uri uri) {
            File temporary = null;
            try {
                Activity activity = getActivity();
                ContentResolver resolver = activity.getContentResolver();
                String displayName = displayName(resolver, uri);
                String extension = extension(displayName, resolver.getType(uri));
                if (extension == null) throw new Exception("Formato no compatible. Usa MP3, WAV u OGG.");
                File root = activity.getExternalFilesDir(null);
                if (root == null) root = activity.getFilesDir();
                File directory = new File(root, "RadioLocal");
                if (!directory.exists() && !directory.mkdirs()) throw new Exception("No se pudo crear la biblioteca local.");
                temporary = File.createTempFile("radio_elqui_", ".importing", directory);
                MessageDigest digest = MessageDigest.getInstance("SHA-256");
                long bytes = 0;
                try (InputStream input = resolver.openInputStream(uri);
                     FileOutputStream output = new FileOutputStream(temporary)) {
                    if (input == null) throw new Exception("Android no permitio leer el archivo.");
                    byte[] buffer = new byte[1024 * 1024];
                    int count;
                    while ((count = input.read(buffer)) >= 0) {
                        bytes += count;
                        if (bytes > 512L * 1024L * 1024L) throw new Exception("El archivo supera 512 MB.");
                        digest.update(buffer, 0, count);
                        output.write(buffer, 0, count);
                    }
                }
                if (bytes == 0) throw new Exception("El archivo esta vacio.");
                String hash = hex(digest.digest());
                File duplicate = findDuplicate(directory, temporary.length(), hash);
                if (duplicate != null) {
                    temporary.delete();
                    send("OK|" + duplicate.getAbsolutePath());
                    return;
                }
                String base = safeName(stripExtension(displayName));
                File destination = new File(directory, base + extension);
                for (int suffix = 2; destination.exists(); suffix++)
                    destination = new File(directory, base + " (" + suffix + ")" + extension);
                if (!temporary.renameTo(destination)) throw new Exception("No se pudo finalizar la copia privada.");
                send("OK|" + destination.getAbsolutePath());
            } catch (Exception exception) {
                if (temporary != null) temporary.delete();
                send("ERR|" + exception.getMessage());
            }
        }

        private File findDuplicate(File directory, long length, String expectedHash) throws Exception {
            File[] files = directory.listFiles();
            if (files == null) return null;
            for (File file : files) {
                if (!file.isFile() || file.getName().endsWith(".importing") || file.length() != length) continue;
                if (expectedHash.equals(hash(file))) return file;
            }
            return null;
        }

        private String hash(File file) throws Exception {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            try (FileInputStream input = new FileInputStream(file)) {
                byte[] buffer = new byte[1024 * 1024];
                int count;
                while ((count = input.read(buffer)) >= 0) digest.update(buffer, 0, count);
            }
            return hex(digest.digest());
        }

        private static String displayName(ContentResolver resolver, Uri uri) {
            try (Cursor cursor = resolver.query(uri, new String[] { OpenableColumns.DISPLAY_NAME }, null, null, null)) {
                if (cursor != null && cursor.moveToFirst()) return cursor.getString(0);
            }
            return "audio_personal";
        }

        private static String extension(String name, String mime) {
            String lower = name == null ? "" : name.toLowerCase();
            if (lower.endsWith(".mp3")) return ".mp3";
            if (lower.endsWith(".wav")) return ".wav";
            if (lower.endsWith(".ogg")) return ".ogg";
            if ("audio/mpeg".equals(mime)) return ".mp3";
            if ("audio/wav".equals(mime) || "audio/x-wav".equals(mime)) return ".wav";
            if ("audio/ogg".equals(mime)) return ".ogg";
            return null;
        }

        private static String stripExtension(String name) {
            if (name == null) return "audio_personal";
            int dot = name.lastIndexOf('.');
            return dot > 0 ? name.substring(0, dot) : name;
        }

        private static String safeName(String value) {
            String clean = value.replaceAll("[\\\\/:*?\"<>|]", "_").trim();
            return clean.length() == 0 ? "audio_personal" : clean;
        }

        private static String hex(byte[] bytes) {
            StringBuilder output = new StringBuilder(bytes.length * 2);
            for (byte value : bytes) output.append(String.format("%02x", value));
            return output.toString();
        }

        private void send(String message) {
            Bundle args = getArguments();
            UnityPlayer.UnitySendMessage(args.getString("gameObject"), args.getString("callback"), message);
        }
    }
}
