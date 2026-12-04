import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Locale;
import java.util.zip.CRC32;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;
import java.util.zip.ZipOutputStream;

/**
 * Copies an App Bundle without its v1 signature, the manifest and signature files under META-INF, so that jarsigner
 * signs the copy with the upload key alone (P12 item 9; tools/build-release.sh). Every other entry keeps its name, its
 * time and its method: a stored entry stays stored. It runs as a single source file on the JDK that Unity ships:
 * java StripSignature.java in.aab out.aab. Exit codes: 0 when the copy was written; 1 when a file could not be read or
 * written; 2 for wrong arguments.
 */
public final class StripSignature {
    private StripSignature() {
    }

    public static void main(String[] arguments) {
        if (arguments.length != 2) {
            System.err.println("StripSignature: usage: java StripSignature.java <bundle> <copy>");
            System.exit(2);
        }

        try {
            int removed = copyWithoutSignature(Path.of(arguments[0]), Path.of(arguments[1]));
            System.out.println("StripSignature: " + removed + " signature entries left out");
        } catch (IOException problem) {
            System.err.println("StripSignature: " + problem.getMessage());
            System.exit(1);
        }
    }

    /** Writes the copy and returns how many signature entries it left out. */
    private static int copyWithoutSignature(Path bundle, Path copy) throws IOException {
        int removed = 0;
        try (ZipInputStream in = new ZipInputStream(Files.newInputStream(bundle));
             ZipOutputStream out = new ZipOutputStream(Files.newOutputStream(copy))) {
            for (ZipEntry entry = in.getNextEntry(); entry != null; entry = in.getNextEntry()) {
                if (isSignature(entry.getName())) {
                    removed++;
                    continue;
                }

                byte[] content = in.readAllBytes();
                ZipEntry kept = new ZipEntry(entry.getName());
                kept.setTime(entry.getTime());
                kept.setMethod(entry.getMethod());
                if (entry.getMethod() == ZipEntry.STORED) {
                    CRC32 crc = new CRC32();
                    crc.update(content);
                    kept.setSize(content.length);
                    kept.setCompressedSize(content.length);
                    kept.setCrc(crc.getValue());
                }

                out.putNextEntry(kept);
                out.write(content);
                out.closeEntry();
            }
        }

        return removed;
    }

    /** The v1 signature's files: META-INF/MANIFEST.MF and META-INF's .SF, .RSA, .DSA and .EC files. */
    private static boolean isSignature(String name) {
        String upper = name.toUpperCase(Locale.ROOT);
        if (!upper.startsWith("META-INF/") || upper.indexOf('/', "META-INF/".length()) >= 0) {
            return false;
        }

        return upper.equals("META-INF/MANIFEST.MF") || upper.endsWith(".SF") || upper.endsWith(".RSA")
            || upper.endsWith(".DSA") || upper.endsWith(".EC");
    }
}
