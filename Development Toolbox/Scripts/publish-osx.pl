#!/usr/bin/perl

use File::chdir;
use Cwd qw(abs_path);

$script_dir = `pwd`;
$rel_dir = abs_path("../../Release");
$signing_identity = "5DD216F3182127A11B54C5610910177D6C9397C3";
$packing_identity = "85F21AE4900BF0E0D7BEB0661D83ED56BA67245B";
$notary_identity = "notarytool-password";



my $csproj = "../../Infirmary Integrated/Infirmary Integrated.csproj";

open my $fh, '<', $csproj or die "can't open $csproj: $!\n";
my $xml = do { local $/; <$fh> };
close $fh;

my ($version) = $xml =~ /<Version>\s*(.*?)\s*<\/Version>/;
die "no <Version> tag in $csproj\n" unless defined $version;

print "Detected program version for packing: $version\n";


# Populate @to_process with Release packages found

opendir($dh, $rel_dir) or die "Cannot open directory $rel_dir: $!";
@rel_files = grep { -f "$rel_dir/$_" } readdir($dh);
closedir($dh);

$zip_x64 = "";
$zip_arm = "";

foreach $file (@rel_files) {
    if ($file =~ /osx-arm64/) {
        $zip_arm = $file;
    } elsif ($file =~ /osx-x64/) {
        $zip_x64 = $file;
    }
}

if ($zip_arm eq "") {
    print "Missing arm64 build! Cannot 'lipo' without both arm64 & amd64 builds. Exiting.\n";
    exit();
} elsif ($zip_x64 eq "") {
    print "Missing amd64 build! Cannot 'lipo' without both arm64 & amd64 builds. Exiting.\n";
    exit();
}

$tmp_arm_uuid = `uuidgen`;
$tmp_x64_uuid = `uuidgen`;
$tmp_uni_uuid = `uuidgen`;
chomp $tmp_arm_uuid;        # Remove trailing newline!
chomp $tmp_x64_uuid;        # Remove trailing newline!
chomp $tmp_uni_uuid;        # Remove trailing newline!
$tmp_dir_arm = "/tmp/$tmp_arm_uuid";
$tmp_dir_x64 = "/tmp/$tmp_x64_uuid";
$tmp_dir_uni = "/tmp/$tmp_uni_uuid";

# ##########
# Unpack the arm and x64 packages into their respective directories
# ##########

sub unpack_files {
    my ($file, $tmp_dir) = @_;

    print "\n";
    print "Processing package for packing: " . $file . "\n";    
    print "Creating temporary directory: $tmp_dir\n";

    `mkdir "$tmp_dir"`;

    print "Unzipping $file to $tmp_dir ...\n";
    `unzip $rel_dir/$file -d $tmp_dir`;

    `rm $rel_dir/$file`;
}

unpack_files($zip_arm, $tmp_dir_arm);
unpack_files($zip_x64, $tmp_dir_x64);


# ##########
# Create the universal binary with lipo
# ##########

print "\nCreating temporary folder for universal binary: $tmp_dir_uni\n\n";
`cp -r $tmp_dir_x64 $tmp_dir_uni`;


$app_dir_arm = "$tmp_dir_arm/Infirmary Integrated.app/Contents/MacOS";
$app_dir_x64 = "$tmp_dir_x64/Infirmary Integrated.app/Contents/MacOS";
$app_dir_uni = "$tmp_dir_uni/Infirmary Integrated.app/Contents/MacOS";    

opendir($dh, $app_dir_arm) or die "Cannot open directory $app_dir_arm: $!";
@lipo_files = grep { -f "$app_dir_arm/$_" } readdir($dh);
closedir($dh);

foreach $file (@lipo_files) {

    if ($file =~ /$.ico/ || $file =~ /$.pdb/) {
        print "Skipping non-code file: $app_dir_uni/$file\n";
    } elsif ($file =~ /\Qlibvlc.dylib\E/){
        print "Skipping libvlc.dylib- only x86 and needs emulation\n";
    } else {
        $info = `lipo -info "$app_dir_uni/$file"`;
        if ($info =~ /^Non-fat/) {
            print "Creating lipo universal file: $app_dir_uni/$file\n";
            `rm "$app_dir_uni/$file"`;
            `lipo -create "$app_dir_arm/$file" "$app_dir_x64/$file" -output "$app_dir_uni/$file"`;
        } else {
            print "Skipping file: $app_dir_uni/$file\n";
        }
    }
}

print "\nFinished creating universal binary in $tmp_dir_uni\n";


# ##########
# Pack, sign, and notarize with Velopack (vpk)
# ##########

my $vpk_path = $ENV{VPK} // do {
    my $p = File::Spec->catfile($ENV{HOME}, '.dotnet', 'tools', 'vpk');
    -x $p ? $p : die "vpk not found at $p — set \$VPK\n";
};


print "Starting Velopack (vpk)\n";

my @vpk = (
    $vpk_path,              'pack',
    '--channel',            'osx',
    '--packId',             'infirmary-integrated',
    '--packVersion',        $version,
    '--packTitle',          "Infirmary Integrated",
    '--outputDir',          "$rel_dir/vpk",
    '--packDir',            "$tmp_dir_uni/Infirmary Integrated.app",
    '--signAppIdentity',    $signing_identity,
    '--signInstallIdentity',$packing_identity,
    '--notaryProfile',      $notary_identity
);

system(@vpk) == 0 or die "vpk pack failed: $?";

